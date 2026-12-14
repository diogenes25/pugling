using Microsoft.EntityFrameworkCore;
using Pugling.Api.Data;

namespace Pugling.Api.Services.Supervisor;

/// <summary>
/// The backend's one timer (B-734): every quarter of an hour it makes today's plan for each child whose planner is on, so
/// the plan stands from 6 a.m. even before the child opens the app. It calls the same <see cref="DailyPlanner.EnsureTodayAsync"/>
/// as the first request - one code path - and is switched off with <c>Planner:BackgroundEnabled=false</c> (the test hosts),
/// like <c>RateLimiting:LoginEnabled</c>.
/// </summary>
public sealed class DailyPlanTimer(IServiceScopeFactory scopes, TimeProvider time, ILogger<DailyPlanTimer> logger)
    : BackgroundService
{
    /// <summary>How often the timer looks; a plan is due once a day, so a quarter of an hour late is still before school.</summary>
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
    /// One pass over the children whose planner is on, each in its own scope: a child whose plan fails is logged and skipped,
    /// so it never keeps the timer from the children after it.
    /// </summary>
    public async Task RunOnceAsync(CancellationToken ct)
    {
        await RunPlansAsync(ct);
        await RunRemindersAsync(ct);
    }

    /// <summary>The Web Push reminders of B-1841 - a separate step with its own guard, so it also reaches children whose planner is off of the plan loop and never breaks it.</summary>
    private async Task RunRemindersAsync(CancellationToken ct)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<PushReminderService>().RunOnceAsync(ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Erinnerungsdurchlauf fehlgeschlagen; der nächste Durchlauf versucht es erneut.");
        }
    }

    private async Task RunPlansAsync(CancellationToken ct)
    {
        List<(int Id, PlannerMode Mode)> children;
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var rows = await scope.ServiceProvider.GetRequiredService<PuglingDbContext>().Children.AsNoTracking()
                .Where(c => c.PlannerMode != PlannerMode.Off).Select(c => new { c.Id, c.PlannerMode }).ToListAsync(ct);
            children = [.. rows.Select(c => (c.Id, c.PlannerMode))];
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // A failed pass must not stop the host (a background exception does by default); the next tick tries again.
            logger.LogError(ex, "Tagesplaner-Durchlauf fehlgeschlagen; der nächste Durchlauf versucht es erneut.");
            return;
        }
        foreach (var (childId, mode) in children)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<DailyPlanner>().EnsureTodayAsync(childId, ct);
                // An enforced child's missed tasks are settled here too (B-1037), so the penalty does not wait for a login - but
                // only from the plan's hour on: a round begun before midnight still counts for its day when it ends after it.
                var day = scope.ServiceProvider.GetRequiredService<LearningDay>();
                if (mode == PlannerMode.Enforced && day.LocalNow.Hour >= DailyPlanner.ReadyHour)
                {
                    // As on login and purchase (B-752): the class-test preparation is reconciled before the settlement reads it.
                    await scope.ServiceProvider.GetRequiredService<ClassTestPrepService>().ReconcileAsync(childId, day.Today, ct);
                    await scope.ServiceProvider.GetRequiredService<PositionProgressService>().SettleClosedPeriodsAsync(childId,
                        day.Today, ct);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Tagesplan für Kind {ChildId} fehlgeschlagen; der nächste Durchlauf oder Zugriff versucht es erneut.",
                    childId);
            }
        }
    }
}
