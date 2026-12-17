using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Services.Shared;

/// <summary>Minimum practice time from the configuration (section <c>Gamification:StudyTime</c>, B-5212); a child may override both.</summary>
public class StudyTimeOptions
{
    /// <summary>Configuration section.</summary>
    public const string SectionName = "Gamification:StudyTime";

    /// <summary>Minutes of active practice a day when the child sets no own amount.</summary>
    public int MinutesPerDay { get; set; } = 30;

    /// <summary>Coins a day under the minimum costs when the child sets no own amount.</summary>
    public int PenaltyCoins { get; set; } = 5;

    /// <summary>
    /// First learning day the minimum may bill at all - the day it went live. A child whose planner was enforced before owes
    /// nothing for the days before, when there was no minimum to meet. <c>null</c> = no such floor.
    /// </summary>
    public DateOnly? InForceFrom { get; set; }
}

/// <summary>
/// The daily minimum practice time (B-5212): what a child owes, what it did, and the lazy penalty for a day that fell short.
/// Only the <b>active</b> seconds of practice sessions count - the heartbeat time the server clamps per beat and by the wall
/// clock since the child's previous beat (<see cref="CreditBeatAsync"/>), free practice included; a round a supervisor played in the child's name does not (the child
/// did not learn - the global query filter on <see cref="PracticeSession"/> hides those rounds from every read here). The tower game has its own clock and reading an explanation sends no heartbeat, so neither counts. The
/// minimum is judged only while the child's planner is enforced, only from the day it was switched on and the amounts were
/// last set, and only on days with an active, running plan, so switching it on or changing it never bills the past; a pause is let off like it is for the duty. Unlike the duty it owes on Sundays too.
/// </summary>
public class StudyTimeService(PuglingDbContext db, TimeProvider time, DutyCalendar calendar, IOptions<StudyTimeOptions> options)
{
    /// <summary>What one day looks like against the minimum: what is owed, what was done.</summary>
    public readonly record struct DayStatus(int RequiredSeconds, int DoneSeconds)
    {
        /// <summary>Seconds still missing, never negative.</summary>
        public int RemainingSeconds => Math.Max(0, RequiredSeconds - DoneSeconds);

        /// <summary>Whether the minimum is met; a day without a minimum is always met.</summary>
        public bool Met => RemainingSeconds == 0;
    }

    /// <summary>The minutes and the penalty a child has - its own values, else the server defaults.</summary>
    public async Task<(int Minutes, int PenaltyCoins)> AmountsAsync(int childId, CancellationToken ct)
    {
        var child = await db.Children.AsNoTracking().Where(c => c.Id == childId)
            .Select(c => new { c.DailyStudyMinutes, c.StudyTimePenaltyCoins }).FirstOrDefaultAsync(ct);
        return (child?.DailyStudyMinutes ?? options.Value.MinutesPerDay, child?.StudyTimePenaltyCoins ?? options.Value.PenaltyCoins);
    }

    /// <summary>The day against the minimum, for the child's own view; the minimum is shown whatever the planner mode is.</summary>
    public async Task<DayStatus> StatusAsync(int childId, DateOnly day, CancellationToken ct)
    {
        var (minutes, _) = await AmountsAsync(childId, ct);
        var done = await db.PracticeSessions.AsNoTracking()
            .Where(s => s.StudyPlan!.ChildId == childId && s.Day == day)
            .SumAsync(s => (int?)s.ActiveSeconds, ct) ?? 0;
        return new DayStatus(Math.Max(0, minutes) * 60, done);
    }

    /// <summary>Upper bound of the seconds one heartbeat may credit (anti time cheat).</summary>
    public const int MaxBeatSeconds = 120;

    /// <summary>
    /// Credits one active heartbeat of <paramref name="seconds"/> to <paramref name="session"/> (saved by the caller). A beat
    /// credits at most the wall-clock time since the child's previous beat in any of its rounds, or since this round began:
    /// a round left open since the morning, or five rounds beaten at once, cannot buy the daily minimum in a second. The
    /// child's beat stamp moves by compare-and-swap, so parallel beats cannot each claim the same gap. A round a supervisor
    /// plays in the child's name counts for nothing here and keeps only its own wall-clock cap.
    /// </summary>
    public async Task CreditBeatAsync(PracticeSession session, int seconds, CancellationToken ct)
    {
        var claimed = Math.Clamp(seconds, 0, MaxBeatSeconds);
        if (claimed == 0) return;
        var now = time.GetUtcNow().UtcDateTime;
        if (session.Impersonated)
        {
            var sinceStart = (int)Math.Max(0, (now - session.StartedAt).TotalSeconds);
            session.ActiveSeconds += Math.Min(claimed, Math.Max(0, sinceStart - session.ActiveSeconds));
            return;
        }

        var childId = await db.StudyPlans.AsNoTracking().Where(p => p.Id == session.StudyPlanId).Select(p => p.ChildId).FirstAsync(ct);
        var lastBeat = await db.Children.AsNoTracking().Where(c => c.Id == childId).Select(c => c.LastPracticeBeatAt).FirstAsync(ct);
        var since = lastBeat is { } beat && beat > session.StartedAt ? beat : session.StartedAt;
        var elapsed = (int)Math.Max(0, Math.Floor((now - since).TotalSeconds));
        var credit = Math.Min(claimed, elapsed);
        if (credit == 0) return;
        // Capped by the wall clock: the uncredited fraction of a second stays with the next beat. Capped by the claim: the
        // idle rest of the gap is gone, an inactive stretch banks nothing.
        var stamp = credit == elapsed ? since.AddSeconds(credit) : now;
        var swapped = await db.Children.Where(c => c.Id == childId && c.LastPracticeBeatAt == lastBeat)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.LastPracticeBeatAt, stamp), ct);
        if (swapped == 1) session.ActiveSeconds += credit;
    }

    /// <summary>
    /// Replaces the child's minimum and its penalty (<c>null</c> = server default). The closed days are settled first under
    /// the amounts they were owed under, and changed amounts apply from <paramref name="today"/> on - never to a closed day.
    /// </summary>
    public async Task SetAmountsAsync(int childId, int? minutes, int? penaltyCoins, DateOnly today, CancellationToken ct)
    {
        await SettleAsync(childId, today, ct);
        var child = await db.Children.FirstAsync(c => c.Id == childId, ct);
        if (child.DailyStudyMinutes == minutes && child.StudyTimePenaltyCoins == penaltyCoins) return;
        child.DailyStudyMinutes = minutes;
        child.StudyTimePenaltyCoins = penaltyCoins;
        if (child.StudyTimeSince is not { } since || since < today) child.StudyTimeSince = today;
        await db.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Books the penalty once for every closed day since the minimum applies - from the day the minimum went live
    /// (<see cref="StudyTimeOptions.InForceFrom"/>), the planner was enforced and the amounts were last set
    /// (<see cref="Child.StudyTimeSince"/>), at most
    /// <see cref="PositionProgressService.MaxSettleLookbackDays"/> days back - whose practice time stayed under the minimum.
    /// Called at the seams of the duty's settlement (login, shop purchase); idempotent through the unique key in
    /// <see cref="StudyTimePenalty"/>. A day in one of the child's pauses costs nothing, nor does a day without an active,
    /// running plan: there was nothing to practice.
    /// </summary>
    /// <returns>Sum of the coins deducted in this run.</returns>
    public async Task<int> SettleAsync(int childId, DateOnly today, CancellationToken ct)
    {
        var child = await db.Children.FirstOrDefaultAsync(c => c.Id == childId, ct);
        if (child is not { PlannerMode: PlannerMode.Enforced, PlannerSince: { } since }) return 0;
        var minutes = child.DailyStudyMinutes ?? options.Value.MinutesPerDay;
        var amount = child.StudyTimePenaltyCoins ?? options.Value.PenaltyCoins;
        if (minutes <= 0 || amount <= 0) return 0;

        var first = new[]
        {
            since, child.StudyTimeSince ?? since, options.Value.InForceFrom ?? since,
            today.AddDays(-PositionProgressService.MaxSettleLookbackDays),
        }.Max();
        if (first >= today) return 0;

        var seconds = await db.PracticeSessions.AsNoTracking()
            .Where(s => s.StudyPlan!.ChildId == childId && s.Day >= first && s.Day < today)
            .GroupBy(s => s.Day).Select(g => new { Day = g.Key, Seconds = g.Sum(s => s.ActiveSeconds) })
            .ToDictionaryAsync(g => g.Day, g => g.Seconds, ct);
        var booked = (await db.StudyTimePenalties.AsNoTracking().Where(p => p.ChildId == childId && p.Day >= first)
            .Select(p => p.Day).ToListAsync(ct)).ToHashSet();
        var plans = await db.StudyPlans.AsNoTracking()
            .Where(p => p.ChildId == childId && p.Active && p.StartDate < today && (p.EndDate == null || p.EndDate >= first))
            .Select(p => new { p.StartDate, p.EndDate }).ToListAsync(ct);
        var dutyDays = await calendar.ForChildAsync(childId, ct);

        var now = time.GetUtcNow().UtcDateTime;
        var added = new List<object>();
        var missed = 0;
        for (var day = first; day < today; day = day.AddDays(1))
        {
            if (booked.Contains(day) || dutyDays.InPause(day)) continue;
            // The same reading of "a plan makes up the day" as the duty's (PositionProgressService.ActiveAndRunning).
            if (!plans.Any(p => p.StartDate <= day && (p.EndDate == null || p.EndDate >= day))) continue;
            var done = seconds.GetValueOrDefault(day);
            if (done >= minutes * 60) continue;
            var penalty = new StudyTimePenalty { ChildId = childId, Day = day, Points = amount, DoneSeconds = done, AppliedAt = now };
            var entry = new ChildPointsEntry
            {
                ChildId = childId,
                Kind = PointKind.GoalPenalty,
                Amount = -amount,
                Reason = $"Mindestlernzeit am {day.Day}.{day.Month}. nicht erreicht ({done / 60} von {minutes} Min.)",
                CreatedAt = now,
            };
            db.StudyTimePenalties.Add(penalty);
            db.ChildPointsEntries.Add(entry);
            added.Add(penalty);
            added.Add(entry);
            missed++;
        }
        if (added.Count == 0) return 0;

        // Wallet invariant: a debiting path bumps the serialization point of the shared balance.
        child.ConcurrencyStamp = Guid.NewGuid();
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // A parallel settlement hit the unique key or the child's stamp - benign: the day is booked already, or the next
            // run books it. Only this run's own rows go, and the child is read again: the caller's other tracked entities stay.
            foreach (var row in added) db.Entry(row).State = EntityState.Detached;
            await db.Entry(child).ReloadAsync(ct);
            return 0;
        }
        return amount * missed;
    }
}
