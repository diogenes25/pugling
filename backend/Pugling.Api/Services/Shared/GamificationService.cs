using Microsoft.EntityFrameworkCore;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Services.Shared;

/// <summary>
/// Evaluates missions (time-bound goals) and achievements (permanent milestones) of a child and
/// credits due rewards idempotently – exactly once per mission/period resp. per achievement (analogous
/// to the former plan-wide progress service). Also returns the current status for the frontend.
/// </summary>
public class GamificationService(PuglingDbContext db, MetricsService metrics, ILogger<GamificationService> logger,
    TimeProvider time)
{
    // MissionStatus/AchievementStatus live in the contract project (Pugling.Contracts.Student).

    /// <summary>Evaluates all active missions and achievements and grants due rewards.</summary>
    public async Task EvaluateAndAwardAsync(int childId, DateOnly today, CancellationToken ct = default)
    {
        var child = await db.Children.FirstOrDefaultAsync(c => c.Id == childId, ct);
        if (child is null) return;
        var now = time.GetUtcNow().UtcDateTime;

        foreach (var m in await db.Missions.Where(m => m.ChildId == childId && m.Active).ToListAsync(ct))
        {
            // `from` IS the period start (or null for OneOff) - no separate key is needed.
            var (from, to) = PeriodWindow(m.Period, today);
            var period = m.Period;
            var current = await metrics.ValueAsync(childId, m.Metric, from, to, today, ct);
            if (current < m.Target || m.RewardPoints <= 0) continue;
            if (await AlreadyAwardedAsync(m.Id, period, from, ct)) continue;

            db.MissionAwards.Add(new MissionAward
            {
                MissionId = m.Id,
                Period = period,
                PeriodStart = from,
                Points = m.RewardPoints,
                AwardedAt = now,
            });
            db.ChildPointsEntries.Add(new ChildPointsEntry
            {
                ChildId = childId,
                Kind = PointKind.Mission,
                Amount = m.RewardPoints,
                Reason = $"Mission erfüllt: {m.Title}",
                CreatedAt = now,
            });
            if (await SaveIgnoringDuplicateAsync(() => AlreadyAwardedAsync(m.Id, period, from, ct), ct))
                logger.LogInformation("Belohnung gebucht: Kind {ChildId} +{Points} (Mission) – \"{Title}\" ({Period} ab {PeriodStart})",
                    childId, m.RewardPoints, m.Title, period, from);
        }

        foreach (var a in await db.Achievements.Where(a => a.ChildId == childId && a.Active).ToListAsync(ct))
        {
            var current = await metrics.ValueAsync(childId, a.Metric, null, null, today, ct);
            if (current < a.Threshold) continue;
            if (await db.AchievementAwards.AnyAsync(x => x.AchievementId == a.Id, ct)) continue;

            db.AchievementAwards.Add(new AchievementAward { AchievementId = a.Id, Points = a.RewardPoints, EarnedAt = now });
            if (a.RewardPoints > 0)
                db.ChildPointsEntries.Add(new ChildPointsEntry
                {
                    ChildId = childId,
                    Kind = PointKind.Achievement,
                    Amount = a.RewardPoints,
                    Reason = $"Auszeichnung erreicht: {a.Title}",
                    CreatedAt = now,
                });
            if (await SaveIgnoringDuplicateAsync(() => db.AchievementAwards.AnyAsync(x => x.AchievementId == a.Id, ct), ct))
                logger.LogInformation("Belohnung gebucht: Kind {ChildId} +{Points} (Auszeichnung) – \"{Title}\"",
                    childId, a.RewardPoints, a.Title);
        }

        await AwardLadderAsync(childId, today, AchievementLadder.CountMetrics, ct);
    }

    /// <summary>
    /// Books the rungs of the two day metrics (<see cref="AchievementLadder.DayMetrics"/>, B-221). Called once the day's
    /// reward chest is earned - at most once per child and day - instead of at every answer: both metrics rest on a scan
    /// over every day of every plan, which costs too much on the answer path.
    /// </summary>
    public Task AwardDayLadderAsync(int childId, DateOnly today, CancellationToken ct) =>
        AwardLadderAsync(childId, today, AchievementLadder.DayMetrics, ct);

    /// <summary>
    /// Books every reached rung of all metrics. For a write that is about to delete what the metrics are computed from
    /// (the planner cutoff): a rung shown as reached but not yet booked would otherwise vanish with its data.
    /// </summary>
    public Task AwardWholeLadderAsync(int childId, DateOnly today, CancellationToken ct) =>
        AwardLadderAsync(childId, today, AchievementLadder.Metrics, ct);

    /// <summary>
    /// Books every rung of <paramref name="ladderMetrics"/> the child has reached and not yet got (B-221). A metric whose
    /// rungs are all booked is not computed again, so the ladder costs nothing once climbed. No ledger row: a rung pays
    /// no points.
    /// </summary>
    private async Task AwardLadderAsync(int childId, DateOnly today, IReadOnlyList<ProgressMetric> ladderMetrics,
        CancellationToken ct)
    {
        var booked = (await db.LadderAwards.AsNoTracking().Where(l => l.ChildId == childId)
                .Select(l => new { l.Metric, l.Threshold }).ToListAsync(ct))
            .Select(l => (l.Metric, l.Threshold)).ToHashSet();
        var open = ladderMetrics
            .Select(m => (Metric: m, Thresholds: AchievementLadder.Thresholds.Where(t => !booked.Contains((m, t))).ToList()))
            .Where(o => o.Thresholds.Count > 0)
            .ToList();
        if (open.Count == 0) return;

        var values = await metrics.LifelongValuesAsync(childId, open.Select(o => o.Metric), today, ct);
        var now = time.GetUtcNow().UtcDateTime;
        var reached = open
            .SelectMany(o => o.Thresholds.Where(t => values.Peak(o.Metric) >= t)
                .Select(t => new LadderAward { ChildId = childId, Metric = o.Metric, Threshold = t, EarnedAt = now }))
            .ToList();
        if (reached.Count == 0) return;

        db.LadderAwards.AddRange(reached);
        // A parallel evaluation may book the same rungs first; the unique index catches it, and any rung it still
        // missed is booked at the next write seam.
        if (await SaveIgnoringDuplicateAsync(() => AnyLadderRungBookedAsync(childId, reached, ct), ct))
            logger.LogInformation("Leiterstufen erreicht: Kind {ChildId} – {Rungs}", childId,
                string.Join(", ", reached.Select(r => $"{r.Metric} {r.Threshold}")));
    }

    /// <summary>Is any of these rungs booked meanwhile? Then a failed save was the parallel evaluation's duplicate.</summary>
    private async Task<bool> AnyLadderRungBookedAsync(int childId, IReadOnlyList<LadderAward> rungs, CancellationToken ct)
    {
        var keys = rungs.Select(r => (r.Metric, r.Threshold)).ToHashSet();
        var booked = await db.LadderAwards.AsNoTracking().Where(l => l.ChildId == childId)
            .Select(l => new { l.Metric, l.Threshold }).ToListAsync(ct);
        return booked.Any(b => keys.Contains((b.Metric, b.Threshold)));
    }

    /// <summary>
    /// The award ladder of every metric for the child's view (B-221) - a pure read view. A rung counts as earned
    /// once booked or once the metric's peak carries it, so a child on an existing database sees its standing before
    /// the next write seam books it, and a broken streak takes no rung back.
    /// </summary>
    public async Task<IReadOnlyList<AchievementLadderStatus>> LadderStatusesAsync(int childId, DateOnly today,
        CancellationToken ct)
    {
        var booked = await db.LadderAwards.AsNoTracking().Where(l => l.ChildId == childId)
            .Select(l => new { l.Metric, l.Threshold, l.EarnedAt }).ToListAsync(ct);
        var values = await metrics.LifelongValuesAsync(childId, AchievementLadder.Metrics, today, ct);

        var result = new List<AchievementLadderStatus>();
        foreach (var metric in AchievementLadder.Metrics)
        {
            var current = values.Current[metric];
            var peak = values.Peak(metric);
            var rungs = AchievementLadder.Thresholds.Select(t =>
            {
                var at = booked.FirstOrDefault(b => b.Metric == metric && b.Threshold == t)?.EarnedAt;
                return new AchievementLadderRung(t, at is not null || peak >= t, at);
            }).ToList();
            result.Add(new AchievementLadderStatus(metric, current, rungs.Count(r => r.Earned),
                rungs.FirstOrDefault(r => !r.Earned)?.Threshold, rungs));
        }
        return result;
    }

    /// <summary>
    /// Current mission status for the display shown to the child/father – a pure read view, without
    /// granting points. Rewards flow at the write seams (repetition, test completion, session end), not
    /// when viewed: a GET must never book points (safe HTTP method, no prefetch/retry side effect).
    /// </summary>
    public async Task<(IReadOnlyList<MissionStatus> Items, int Total)> MissionStatusesAsync(
        int childId, DateOnly today, int skip, int take, CancellationToken ct = default)
    {
        var missions = await db.Missions.AsNoTracking()
            .Where(m => m.ChildId == childId && m.Active)
            .OrderBy(m => m.Id)
            .ToListAsync(ct);

        // Compute the (expensive) metric only for the page returned - not for every mission.
        var items = new List<MissionStatus>();
        foreach (var m in missions.Skip(skip).Take(take))
            items.Add(await MapMissionAsync(childId, m, today, ct));
        return (items, missions.Count);
    }

    private async Task<MissionStatus> MapMissionAsync(int childId, Mission m, DateOnly today, CancellationToken ct)
    {
        var (from, to) = PeriodWindow(m.Period, today);
        var current = await metrics.ValueAsync(childId, m.Metric, from, to, today, ct);
        var completed = await AlreadyAwardedAsync(m.Id, m.Period, from, ct) || current >= m.Target;
        return new MissionStatus(m.Id, m.Title, m.Metric, m.Period, m.Target,
            Math.Min(current, m.Target), completed, m.RewardPoints, to is { } end ? end.DayNumber - today.DayNumber : null);
    }

    /// <summary>Current achievement status (pure read view, without granting points), achieved ones first.</summary>
    public async Task<(IReadOnlyList<AchievementStatus> Items, int Total)> AchievementStatusesAsync(
        int childId, DateOnly today, int skip, int take, CancellationToken ct = default)
    {
        var achievements = await db.Achievements.AsNoTracking().Where(a => a.ChildId == childId && a.Active).ToListAsync(ct);
        // The award lookup is cheap and needed both for the sorting (earned first) and for the earned status -
        // the expensive metric is computed only for the page.
        var awards = await db.AchievementAwards
            .Where(x => achievements.Select(a => a.Id).Contains(x.AchievementId))
            .ToDictionaryAsync(x => x.AchievementId, x => x.EarnedAt, ct);

        var page = achievements
            .OrderByDescending(a => awards.ContainsKey(a.Id)).ThenBy(a => a.Threshold)
            .Skip(skip).Take(take);
        var items = new List<AchievementStatus>();
        foreach (var a in page)
            items.Add(await MapAchievementAsync(childId, a, awards.TryGetValue(a.Id, out var at) ? at : null, today, ct));
        return (items, achievements.Count);
    }

    private async Task<AchievementStatus> MapAchievementAsync(int childId, Achievement a, DateTime? earnedAt,
        DateOnly today, CancellationToken ct)
    {
        var current = await metrics.ValueAsync(childId, a.Metric, null, null, today, ct);
        return new AchievementStatus(a.Id, a.Title, a.Icon, a.Metric, a.Threshold,
            current, earnedAt is not null, earnedAt, a.RewardPoints);
    }

    /// <summary>Status of a single mission of the child (single view); <c>null</c> if not present/active/own.</summary>
    public async Task<MissionStatus?> MissionStatusAsync(int childId, int missionId, DateOnly today,
        CancellationToken ct = default)
    {
        var m = await db.Missions.AsNoTracking().FirstOrDefaultAsync(m => m.Id == missionId && m.ChildId == childId && m.Active, ct);
        return m is null ? null : await MapMissionAsync(childId, m, today, ct);
    }

    /// <summary>Status of a single achievement of the child (single view); <c>null</c> if not present/active/own.</summary>
    public async Task<AchievementStatus?> AchievementStatusAsync(int childId, int achievementId, DateOnly today,
        CancellationToken ct = default)
    {
        var a = await db.Achievements.AsNoTracking().FirstOrDefaultAsync(a => a.Id == achievementId && a.ChildId == childId && a.Active, ct);
        if (a is null) return null;

        var at = await db.AchievementAwards.Where(x => x.AchievementId == a.Id).Select(x => (DateTime?)x.EarnedAt).FirstOrDefaultAsync(ct);
        return await MapAchievementAsync(childId, a, at, today, ct);
    }

    /// <summary>
    /// Daily/weekly/one-time window. <c>From</c> is at the same time the period start of the grant
    /// (<c>null</c> for <see cref="MissionPeriod.OneOff"/> – there is no period there).
    /// <para>
    /// This used to carry an additional text key that computed the week as <c>2026-W27</c> from
    /// <c>ISOWeek</c>, while the Monday of that very week already sat right next to it: two
    /// representations of the same period, one of which had to be parsed. The Monday determines the
    /// ISO week unambiguously, so the change is behaviour-preserving.
    /// </para>
    /// </summary>
    private static (DateOnly? From, DateOnly? To) PeriodWindow(MissionPeriod period, DateOnly today) =>
        period switch
        {
            MissionPeriod.Daily => (today, today),
            // Monday of the ISO week (DayOfWeek: Sun=0 → 6 days back, Mon=1 → 0).
            MissionPeriod.Weekly => WeekMonday(today) is var monday ? (monday, monday.AddDays(6)) : default,
            _ => (null, null),
        };

    /// <summary>Monday of the ISO week of <paramref name="day"/> - the one week boundary (of the learning day, B-730) shared with the week comparison (B-253).</summary>
    public static DateOnly WeekMonday(DateOnly day) => day.AddDays(-(((int)day.DayOfWeek + 6) % 7));

    /// <summary>
    /// Is this mission's reward for this period already there? The period kind belongs in the condition: on
    /// the entry it is a snapshot, and after a switch from daily to weekly the same period start points at
    /// two different periods.
    /// </summary>
    private Task<bool> AlreadyAwardedAsync(int missionId, MissionPeriod period, DateOnly? periodStart,
        CancellationToken ct) =>
        db.MissionAwards.AnyAsync(a => a.MissionId == missionId
            && a.Period == period && a.PeriodStart == periodStart, ct);

    /// <summary>
    /// Saves; a parallel duplicate request is caught by the unique index, without duplicate points/500.
    /// Returns <c>true</c> if a booking actually happened, <c>false</c> for a caught duplicate –
    /// so that the caller only writes genuine bookings to the audit log. <paramref name="alreadyAwardedAsync"/>
    /// checks whether the reward already exists in the meantime (due to the competing request).
    /// </summary>
    private async Task<bool> SaveIgnoringDuplicateAsync(Func<Task<bool>> alreadyAwardedAsync, CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateException ex)
        {
            // Catch only the expected double request: if the reward now already shows up, it was the unique
            // index race → benign. Otherwise a real DB error (FK, NOT NULL, …) → rethrow, so that legitimate
            // points are not lost silently.
            if (!await alreadyAwardedAsync()) throw;
            logger.LogWarning(ex, "Doppelte Gamification-Belohnung abgefangen (Unique-Index)");
            foreach (var entry in db.ChangeTracker.Entries().Where(e => e.State == EntityState.Added))
                entry.State = EntityState.Detached;
            return false;
        }
    }
}
