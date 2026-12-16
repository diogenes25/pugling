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
}

/// <summary>
/// The daily minimum practice time (B-5212): what a child owes, what it did, and the lazy penalty for a day that fell short.
/// Only the <b>active</b> seconds of practice sessions count - the heartbeat time the server clamps per beat and by the wall
/// clock since the round began, free practice included; a round a supervisor played in the child's name does not (the child
/// did not learn - the global query filter on <see cref="PracticeSession"/> hides those rounds from every read here). The tower game has its own clock and reading an explanation sends no heartbeat, so neither counts. The
/// minimum is judged only while the child's planner is enforced and only from the day it was switched on, so switching it on
/// never bills the past; a pause is let off like it is for the duty. Unlike the duty it owes on Sundays too.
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

    /// <summary>
    /// Books the penalty once for every closed day since the planner was enforced (at most
    /// <see cref="PositionProgressService.MaxSettleLookbackDays"/> days back) whose practice time stayed under the minimum.
    /// Called at the seams of the duty's settlement (login, shop purchase); idempotent through the unique key in
    /// <see cref="StudyTimePenalty"/>. A day in one of the child's pauses costs nothing.
    /// </summary>
    /// <returns>Sum of the coins deducted in this run.</returns>
    public async Task<int> SettleAsync(int childId, DateOnly today, CancellationToken ct)
    {
        var child = await db.Children.FirstOrDefaultAsync(c => c.Id == childId, ct);
        if (child is not { PlannerMode: PlannerMode.Enforced, PlannerSince: { } since }) return 0;
        var minutes = child.DailyStudyMinutes ?? options.Value.MinutesPerDay;
        var amount = child.StudyTimePenaltyCoins ?? options.Value.PenaltyCoins;
        if (minutes <= 0 || amount <= 0) return 0;

        var first = new[] { since, today.AddDays(-PositionProgressService.MaxSettleLookbackDays) }.Max();
        if (first >= today) return 0;

        var seconds = await db.PracticeSessions.AsNoTracking()
            .Where(s => s.StudyPlan!.ChildId == childId && s.Day >= first && s.Day < today)
            .GroupBy(s => s.Day).Select(g => new { Day = g.Key, Seconds = g.Sum(s => s.ActiveSeconds) })
            .ToDictionaryAsync(g => g.Day, g => g.Seconds, ct);
        var booked = (await db.StudyTimePenalties.AsNoTracking().Where(p => p.ChildId == childId && p.Day >= first)
            .Select(p => p.Day).ToListAsync(ct)).ToHashSet();
        var dutyDays = await calendar.ForChildAsync(childId, ct);

        var now = time.GetUtcNow().UtcDateTime;
        var missed = new List<DateOnly>();
        for (var day = first; day < today; day = day.AddDays(1))
        {
            if (booked.Contains(day) || dutyDays.InPause(day)) continue;
            var done = seconds.GetValueOrDefault(day);
            if (done >= minutes * 60) continue;
            missed.Add(day);
            db.StudyTimePenalties.Add(new StudyTimePenalty { ChildId = childId, Day = day, Points = amount, DoneSeconds = done, AppliedAt = now });
            db.ChildPointsEntries.Add(new ChildPointsEntry
            {
                ChildId = childId,
                Kind = PointKind.GoalPenalty,
                Amount = -amount,
                Reason = $"Mindestlernzeit am {day.Day}.{day.Month}. nicht erreicht ({done / 60} von {minutes} Min.)",
                CreatedAt = now,
            });
        }
        if (missed.Count == 0) return 0;

        // Wallet invariant: a debiting path bumps the serialization point of the shared balance.
        child.ConcurrencyStamp = Guid.NewGuid();
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // A parallel settlement hit the unique key or the child's stamp - benign: the day is booked already, or the next run books it.
            db.ChangeTracker.Clear();
            return 0;
        }
        return amount * missed.Count;
    }
}
