using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Pugling.Api.Data;
using Pugling.Api.Models;
using Pugling.Api.Services.Shared.Push;

namespace Pugling.Api.Services.Supervisor;

/// <summary>Configuration section <c>Reminders</c> (B-1841, decisions 1 and 2).</summary>
public sealed class ReminderOptions
{
    /// <summary>The configuration section.</summary>
    public const string SectionName = "Reminders";

    /// <summary>Whether reminders are sent at all.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>First local hour a reminder may go out (18 = 18:00 German time).</summary>
    public int Hour { get; set; } = 18;

    /// <summary>Local hour the quiet time starts; from then until the next <see cref="Hour"/> nothing is sent, and nothing is caught up.</summary>
    public int QuietFrom { get; set; } = 21;
}

/// <summary>
/// The Web Push reminder of B-1841: from <see cref="ReminderOptions.Hour"/> until the quiet time, once per learning day, each child
/// whose enforced plan still has an open task today gets one line naming the penalty, and each supervisor who switched the digest
/// on gets one line naming the children concerned. "Open" is the penalty's own rule - a not-done, not-struck task of today's
/// plan on a day that owes a duty (<see cref="ChildDutyDays.DayOwesDuty"/>: not Sunday, not in a pause) - so a reminder never
/// warns of a penalty that will not come. The sent-record is written before the send: a failing push is not retried every tick.
/// </summary>
public sealed class PushReminderService(PuglingDbContext db, DutyCalendar duty, LearningDay day, TimeProvider time, IPushSender sender,
    IOptions<ReminderOptions> options, ILogger<PushReminderService> logger)
{
    /// <summary>One pass (the timer calls it every tick); returns how many messages were handed to the push service.</summary>
    public async Task<int> RunOnceAsync(CancellationToken ct)
    {
        var o = options.Value;
        var hour = day.LocalNow.Hour;
        if (!o.Enabled || hour < o.Hour || hour >= o.QuietFrom) return 0;
        var today = day.Today;

        var open = await OpenDutiesAsync(today, ct);
        if (open.Count == 0) return 0;
        var sent = 0;

        // The child's own reminder: its student account(s).
        var childAccounts = await db.AccountProfiles.AsNoTracking()
            .Where(p => p.Role == ProfileRole.Student && p.ChildId != null && open.Keys.Contains(p.ChildId.Value))
            .Select(p => new { p.AccountId, ChildId = p.ChildId!.Value }).ToListAsync(ct);
        foreach (var a in childAccounts)
        {
            var d = open[a.ChildId];
            var text = d.Penalty > 0
                ? $"Heute ist noch etwas offen. Sonst kostet es {d.Penalty} Münzen."
                : "Heute ist noch etwas offen. Schaffst du es noch?";
            sent += await SendOnceAsync(a.AccountId, PushReminderKind.Child, today, "Pugling", text, "/sohn", ct);
        }

        // The supervisor's digest: one line over the children of the adult who switched it on.
        var digests = await db.Adults.AsNoTracking().Where(a => a.PushDigest)
            .Select(a => new
            {
                a.Id,
                Accounts = db.AccountProfiles.Where(p => p.Role == ProfileRole.Supervisor && p.AdultId == a.Id).Select(p => p.AccountId).ToList(),
                Children = db.SupervisorLinks.Where(l => l.SupervisorId == a.Id).Select(l => l.StudentId).ToList(),
            }).ToListAsync(ct);
        foreach (var adult in digests)
        {
            var names = adult.Children.Where(open.ContainsKey).Select(c => open[c].Name).Order().ToList();
            if (names.Count == 0) continue;
            foreach (var accountId in adult.Accounts)
                sent += await SendOnceAsync(accountId, PushReminderKind.Digest, today, "Pugling",
                    $"Noch nicht geübt: {string.Join(", ", names)}", "/vater", ct);
        }
        return sent;
    }

    private const int SqliteUniqueViolation = 2067;

    private sealed record OpenDuty(string Name, int Penalty);

    /// <summary>The children with an open task today, by child id.</summary>
    private async Task<Dictionary<int, OpenDuty>> OpenDutiesAsync(DateOnly today, CancellationToken ct)
    {
        var rows = await db.DailyTasks.AsNoTracking()
            .Where(t => t.DailyPlan!.Day == today && t.DailyPlan.Mode == PlannerMode.Enforced && t.DoneAt == null && t.StruckAt == null
                && t.PlanPositionId != null && t.DailyPlan.Child!.PlannerMode == PlannerMode.Enforced)
            .Select(t => new { t.DailyPlan!.ChildId, t.DailyPlan.Child!.Name, t.DailyPlan.Child.PenaltyCoinsPerMissedTask })
            .Distinct().ToListAsync(ct);
        var result = new Dictionary<int, OpenDuty>();
        foreach (var r in rows)
        {
            // The same rule as the penalty: Sunday and pauses owe nothing.
            if (!(await duty.ForChildAsync(r.ChildId, ct)).DayOwesDuty(today)) continue;
            result[r.ChildId] = new(r.Name, r.PenaltyCoinsPerMissedTask ?? 0);
        }
        return result;
    }

    private async Task<int> SendOnceAsync(int accountId, PushReminderKind kind, DateOnly today, string title, string body, string url,
        CancellationToken ct)
    {
        var subs = await db.PushSubscriptions.Where(s => s.AccountId == accountId).ToListAsync(ct);
        if (subs.Count == 0) return 0;
        if (await db.PushReminderLogs.AnyAsync(l => l.AccountId == accountId && l.Kind == kind && l.Day == today, ct)) return 0;
        var log = new PushReminderLog { AccountId = accountId, Kind = kind, Day = today, SentAt = time.GetUtcNow().UtcDateTime };
        db.PushReminderLogs.Add(log);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException e) when (e.InnerException is SqliteException { SqliteExtendedErrorCode: SqliteUniqueViolation })
        {
            // A parallel pass recorded it first - it sends, we do not. The failed row must leave the tracker, or the next
            // account's save would retry it and fail again.
            db.Entry(log).State = EntityState.Detached;
            return 0;
        }
        var payload = JsonSerializer.Serialize(new { title, body, url });
        var delivered = 0;
        foreach (var s in subs)
        {
            var outcome = await sender.SendAsync(s, payload, ct);
            if (outcome == PushOutcome.Sent) delivered++;
            else if (outcome == PushOutcome.Gone) db.PushSubscriptions.Remove(s);
            else logger.LogWarning("Push für Konto {AccountId} nicht zugestellt.", accountId);
        }
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            // A subscription deleted meanwhile (the user switched the device off): nothing left to remove, the pass goes on.
        }
        return delivered;
    }
}
