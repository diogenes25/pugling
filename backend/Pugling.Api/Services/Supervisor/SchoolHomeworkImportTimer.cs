using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Pugling.Api.Data;
using Pugling.Api.Errors;

namespace Pugling.Api.Services.Supervisor;

/// <summary>
/// The daily homework import (B-1260): on school days (Monday to Friday, German time) from
/// <see cref="WebUntisOptions.DailyImportAt"/> on, it takes the homework of every child with a school access over into the
/// day's homework, once per child and day. It ticks every quarter of an hour, so a server started after two o'clock still
/// imports that day, and a school unreachable at two is tried again on the next tick. Switched off with
/// <c>WebUntis:DailyImportEnabled=false</c> (the test hosts).
/// </summary>
public sealed class SchoolHomeworkImportTimer(IServiceScopeFactory scopes, TimeProvider time, IOptions<WebUntisOptions> options,
    ILogger<SchoolHomeworkImportTimer> logger) : BackgroundService
{
    /// <summary>How often the timer looks; homework is due once a day, a quarter of an hour late changes nothing.</summary>
    public static readonly TimeSpan Interval = TimeSpan.FromMinutes(15);

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval, time);
        do
        {
            await RunOnceAsync(stoppingToken);
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    /// <summary>
    /// One pass: nothing on a weekend or before the import time; otherwise each child with a school access not yet imported
    /// today, each in its own scope, so one failing child never keeps the timer from the others.
    /// </summary>
    public async Task RunOnceAsync(CancellationToken ct)
    {
        List<int> children;
        DateOnly today;
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var day = scope.ServiceProvider.GetRequiredService<LearningDay>();
            var now = day.LocalNow;
            if (now.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday) return;
            if (now.TimeOfDay < options.Value.DailyImportAt.ToTimeSpan()) return;
            today = day.Today;
            children = await scope.ServiceProvider.GetRequiredService<PuglingDbContext>().SchoolAccounts.AsNoTracking()
                .Where(a => a.LastImportOn == null || a.LastImportOn < today).Select(a => a.ChildId).ToListAsync(ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // A failed pass must not stop the host (a background exception does by default); the next tick tries again.
            logger.LogError(ex, "Hausaufgaben-Import fehlgeschlagen; der nächste Durchlauf versucht es erneut.");
            return;
        }

        foreach (var childId in children)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var outcome = await scope.ServiceProvider.GetRequiredService<SchoolHomeworkImportService>().ImportAsync(childId, ct);
                if (outcome.Error is { } error)
                {
                    logger.LogWarning("Hausaufgaben-Import für Kind {ChildId}: {Code}", childId, error.Code);
                    // Only an unreachable school is worth the next tick; a rejected login or a lost password stays so until
                    // the supervisor saves the access again, and retrying it every quarter of an hour only fills the log.
                    if (error.Code == ApiErrors.SchoolUnreachable.Code) continue;
                }
                else if (outcome.Value!.Taken > 0)
                    logger.LogInformation("Hausaufgaben-Import für Kind {ChildId}: {Taken} Aufgaben in {Created} Fächern übernommen.",
                        childId, outcome.Value.Taken, outcome.Value.Created.Count);
                await scope.ServiceProvider.GetRequiredService<PuglingDbContext>().SchoolAccounts
                    .Where(a => a.ChildId == childId)
                    .ExecuteUpdateAsync(a => a.SetProperty(x => x.LastImportOn, today), ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Hausaufgaben-Import für Kind {ChildId} fehlgeschlagen; der nächste Durchlauf versucht es erneut.",
                    childId);
            }
        }
    }
}
