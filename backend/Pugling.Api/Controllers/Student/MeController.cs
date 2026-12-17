using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Pugling.Api.Auth;
using Pugling.Api.Data;
using Pugling.Api.Errors;
using Pugling.Api.Models;

namespace Pugling.Api.Controllers.Student;

/// <summary>
/// Self-service info for the logged-in child: own point balance (wallet) and short profile.
/// Closes the gap that the cross-account point balance would otherwise only be readable by the father
/// (<see cref="Supervisor.ChildrenController"/> is <c>father</c>-only).
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route(ApiRoutes.Student + "/me")]
[Tags("Student – Me")]
[Produces("application/json")]
[Authorize(Roles = Roles.Student)]
public class MeController(PuglingDbContext db, GamificationService gamification,
    WalletService wallet, ShopService shop, PositionProgressService progress, TimeProvider time, LearningDay learningDay,
    ClassTestPrepService classTestPrep, HomeworkService homework, SavingsGoalService savingsGoal, PraiseService praise,
    LearnLevelService learnLevel, StudyTimeService studyTime) : ControllerBase
{
    /// <summary>
    /// Today's practice time against the daily minimum (B-5212): what is owed, what the child did and what is left. Only
    /// active practice in Pugling counts, the tower game does not.
    /// </summary>
    [HttpGet("study-time")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<StudyTimeResponse>> StudyTimeToday(CancellationToken ct)
    {
        var cid = User.ChildId();
        if (cid is null) return Forbid();

        var day = learningDay.Today;
        var status = await studyTime.StatusAsync(cid.Value, day, ct);
        var (minutes, penalty) = await studyTime.AmountsAsync(cid.Value, ct);
        return new StudyTimeResponse(day, minutes, penalty, status.DoneSeconds, status.RemainingSeconds, status.Met);
    }

    /// <summary>Own wallet balance (coins + gems). The individual ledger entries live under <c>points/entries</c>.</summary>
    [HttpGet("points")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<WalletResponse>> Points(CancellationToken ct = default)
    {
        var cid = User.ChildId();
        if (cid is null) return Forbid();

        var (coins, gems) = await wallet.BalancesAsync(cid.Value, ct);
        return new WalletResponse(cid.Value, coins, gems);
    }

    /// <summary>
    /// Own earned coins this week against the own previous week up to the same moment (B-253). Only the child's own
    /// week - no siblings, no ranks (user decision G-6).
    /// </summary>
    [HttpGet("points/week")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<WeekCoinsResponse>> PointsWeek(CancellationToken ct = default)
    {
        var cid = User.ChildId();
        if (cid is null) return Forbid();

        return await wallet.WeekCoinsAsync(cid.Value, time.GetUtcNow().UtcDateTime, ct);
    }

    /// <summary>Own point ledger entries (newest first), paged.</summary>
    /// <param name="skip">Number of ledger entries to skip (paging).</param>
    /// <param name="take">Maximum number of ledger entries (1..500). Total count in the <c>X-Total-Count</c> header.</param>
    /// <param name="ct">Cancellation token.</param>
    [HttpGet("points/entries")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<MyPointsEntryResponse>>> PointsEntries(
        [FromQuery] int skip = 0, [FromQuery] int take = PagingExtensions.DefaultTake,
        CancellationToken ct = default)
    {
        var cid = User.ChildId();
        if (cid is null) return Forbid();

        return await db.ChildPointsEntries
            .AsNoTracking()
            .Where(p => p.ChildId == cid)
            .OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id)
            .Select(p => new MyPointsEntryResponse(p.Id, p.Amount, p.Kind, p.Reason, p.CreatedAt, PointKindCurrency.Of(p.Kind)))
            .ToPagedListAsync(Response, skip, take, ct);
    }

    /// <summary>A single own point ledger entry (detail view for the list under <c>points/entries</c>).</summary>
    [HttpGet("points/entries/{entryId:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MyPointsEntryResponse>> PointsEntry(int entryId, CancellationToken ct = default)
    {
        var cid = User.ChildId();
        if (cid is null) return Forbid();

        var entry = await db.ChildPointsEntries
            .AsNoTracking()
            .Where(p => p.Id == entryId && p.ChildId == cid)
            .Select(p => new MyPointsEntryResponse(p.Id, p.Amount, p.Kind, p.Reason, p.CreatedAt, PointKindCurrency.Of(p.Kind)))
            .FirstOrDefaultAsync(ct);

        return entry is null ? NotFound() : entry;
    }

    /// <summary>Own missions (daily/weekly/extra goals) with current progress (read-only view), paged.</summary>
    /// <param name="skip">Number of missions to skip (paging).</param>
    /// <param name="take">Maximum number of missions (1..500). Total count in the <c>X-Total-Count</c> header.</param>
    /// <param name="ct">Cancellation token.</param>
    [HttpGet("missions")]
    [Tags("Student – Missions")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<MissionStatus>>> Missions(
        [FromQuery] int skip = 0, [FromQuery] int take = PagingExtensions.DefaultTake,
        CancellationToken ct = default)
    {
        var cid = User.ChildId();
        if (cid is null) return Forbid();
        var (items, total) = await gamification.MissionStatusesAsync(cid.Value, learningDay.Today,
            Math.Max(skip, 0), Math.Clamp(take, 0, PagingExtensions.MaxTake), ct);
        Response.Headers["X-Total-Count"] = total.ToString();
        return Ok(items);
    }

    /// <summary>A single own mission (detail view for the list under <c>missions</c>).</summary>
    [HttpGet("missions/{missionId:int}")]
    [Tags("Student – Missions")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MissionStatus>> Mission(int missionId, CancellationToken ct = default)
    {
        var cid = User.ChildId();
        if (cid is null) return Forbid();
        var status = await gamification.MissionStatusAsync(cid.Value, missionId, learningDay.Today, ct);
        return status is null ? NotFound() : status;
    }

    /// <summary>Own awards (badges): achieved and still open, achieved first (read-only view), paged.</summary>
    /// <param name="skip">Number of awards to skip (paging).</param>
    /// <param name="take">Maximum number of awards (1..500). Total count in the <c>X-Total-Count</c> header.</param>
    /// <param name="ct">Cancellation token.</param>
    [HttpGet("achievements")]
    [Tags("Student – Achievements")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<AchievementStatus>>> Achievements(
        [FromQuery] int skip = 0, [FromQuery] int take = PagingExtensions.DefaultTake,
        CancellationToken ct = default)
    {
        var cid = User.ChildId();
        if (cid is null) return Forbid();
        var (items, total) = await gamification.AchievementStatusesAsync(cid.Value, learningDay.Today,
            Math.Max(skip, 0), Math.Clamp(take, 0, PagingExtensions.MaxTake), ct);
        Response.Headers["X-Total-Count"] = total.ToString();
        return Ok(items);
    }

    /// <summary>A single own award (detail view for the list under <c>achievements</c>).</summary>
    [HttpGet("achievements/{achievementId:int}")]
    [Tags("Student – Achievements")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AchievementStatus>> Achievement(int achievementId, CancellationToken ct = default)
    {
        var cid = User.ChildId();
        if (cid is null) return Forbid();
        var status = await gamification.AchievementStatusAsync(cid.Value, achievementId, learningDay.Today, ct);
        return status is null ? NotFound() : status;
    }

    /// <summary>
    /// Own award ladder (B-221): per metric the rungs 5/10/25/50/100, the live value, the level and the next threshold.
    /// The ladder is the same for every child and pays no points; a read-only view that books nothing.
    /// </summary>
    [HttpGet("achievement-ladder")]
    [Tags("Student – Achievements")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<AchievementLadderStatus>>> AchievementLadder(CancellationToken ct)
    {
        var cid = User.ChildId();
        if (cid is null) return Forbid();
        return Ok(await gamification.LadderStatusesAsync(cid.Value, learningDay.Today, ct));
    }

    /// <summary>
    /// Own learn level (B-1156): experience points from graded correct answers (1), met goals (10) and passed tests (25),
    /// the level they reach and the progress inside it. Derived on every read; it books nothing and pays no coins.
    /// </summary>
    [HttpGet("level")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<LearnLevelResponse>> Level(CancellationToken ct)
    {
        var cid = User.ChildId();
        if (cid is null) return Forbid();
        return await learnLevel.ForChildAsync(cid.Value, learningDay.Today, ct);
    }

    /// <summary>Own skin state: gem balance, equipped skin and unlocked skins.</summary>
    [HttpGet("skins")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<SkinStateResponse>> Skins(CancellationToken ct = default)
    {
        var cid = User.ChildId();
        if (cid is null) return Forbid();
        return await SkinStateAsync(cid.Value, ct);
    }

    /// <summary>
    /// Unlocks a skin for the logged-in child: books the cost as a negative point ledger entry
    /// and equips it right away. Cost and ownership are authoritative server-side (no client cheating).
    /// Debit and unlock are committed in one <c>SaveChanges</c>; the concurrency token on the
    /// child prevents two parallel purchases (double-click/retry) from both passing the balance check –
    /// the second one then fails and returns 409 instead of debiting twice.
    /// </summary>
    [HttpPost("skins/{skinId}/purchase")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SkinStateResponse>> PurchaseSkin(string skinId, CancellationToken ct = default)
    {
        var cid = User.ChildId();
        if (cid is null) return Forbid();

        var cost = SkinCatalog.CostOf(skinId);
        if (cost is null) return this.ProblemWithCode(ApiErrors.NotFound, $"Unknown skin '{skinId}'.");

        var child = await db.Children.FirstOrDefaultAsync(c => c.Id == cid, ct);
        if (child is null) return Forbid();
        if (child.OwnedSkins.Contains(skinId))
            return this.ProblemWithCode(ApiErrors.SkinAlreadyUnlocked, "This skin is already unlocked.");

        var gems = await wallet.GemsAsync(cid.Value, ct);
        if (gems < cost)
            return this.ProblemWithCode(ApiErrors.InsufficientGems, $"Not enough gems: {gems}/{cost} for '{skinId}'.");

        db.ChildPointsEntries.Add(new ChildPointsEntry
        {
            ChildId = cid.Value,
            Amount = -cost.Value,
            Kind = PointKind.SkinPurchase,
            Reason = $"Skin freigeschaltet: {skinId}",
            CreatedAt = time.GetUtcNow().UtcDateTime,
        });
        child.OwnedSkins = [.. child.OwnedSkins, skinId]; // reassign: JSON column, no in-place mutation
        child.SelectedSkin = skinId;                       // a purchased skin is equipped right away
        child.ConcurrencyStamp = Guid.NewGuid();           // bump the token → a parallel second entry fails

        if (!await TrySaveAsync(ct))
            return this.ProblemWithCode(ApiErrors.ConcurrencyConflict, "Purchase conflicted with a concurrent action — please try again.");

        return await SkinStateAsync(cid.Value, ct);
    }

    /// <summary>The child's streak shield: ready or not, its gem price and whether one can be bought now (B-594).</summary>
    [HttpGet("streak-shield")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<StreakShieldResponse>> StreakShield(CancellationToken ct = default)
    {
        var cid = User.ChildId();
        if (cid is null) return Forbid();
        return await StreakShieldStateAsync(cid.Value, ct);
    }

    /// <summary>
    /// Buys a streak shield for gems (B-594): one ready at a time and one per week, so a shield stays a rare rescue and
    /// not a way to skip days. <c>409 streak_shield_unavailable</c> when one is ready or bought within the week,
    /// <c>400 insufficient_gems</c> when the gems fall short. The concurrency stamp is bumped like for a skin.
    /// </summary>
    [HttpPost("streak-shield/purchase")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<StreakShieldResponse>> PurchaseStreakShield(CancellationToken ct = default)
    {
        var cid = User.ChildId();
        if (cid is null) return Forbid();
        var child = await db.Children.FirstOrDefaultAsync(c => c.Id == cid, ct);
        if (child is null) return Forbid();

        var now = time.GetUtcNow().UtcDateTime;
        var state = await StreakShieldStateAsync(cid.Value, ct);
        if (state.Ready || await db.StreakShields.AnyAsync(x => x.ChildId == cid && x.BoughtAt > now.AddDays(-7), ct))
            return this.ProblemWithCode(ApiErrors.StreakShieldUnavailable, "A streak shield is ready or was bought within the week.");
        var price = PositionProgressService.StreakShieldGemPrice;
        if (state.Gems < price)
            return this.ProblemWithCode(ApiErrors.InsufficientGems, $"Not enough gems: {state.Gems}/{price} for a streak shield.");

        db.ChildPointsEntries.Add(new ChildPointsEntry
        {
            ChildId = cid.Value,
            Amount = -price,
            Kind = PointKind.StreakShieldPurchase,
            Reason = "Streak-Schutz gekauft",
            CreatedAt = now,
        });
        db.StreakShields.Add(new StreakShield { ChildId = cid.Value, BoughtAt = now });
        child.ConcurrencyStamp = Guid.NewGuid();

        if (!await TrySaveAsync(ct))
            return this.ProblemWithCode(ApiErrors.ConcurrencyConflict, "Purchase conflicted with a concurrent action — please try again.");
        return await StreakShieldStateAsync(cid.Value, ct);
    }

    private async Task<StreakShieldResponse> StreakShieldStateAsync(int childId, CancellationToken ct)
    {
        var shields = await db.StreakShields.AsNoTracking().Where(x => x.ChildId == childId).ToListAsync(ct);
        var gems = await wallet.GemsAsync(childId, ct);
        var ready = shields.Any(x => x.UsedOnDay == null);
        var now = time.GetUtcNow().UtcDateTime;
        var canBuy = !ready && shields.All(x => x.BoughtAt <= now.AddDays(-7))
            && gems >= PositionProgressService.StreakShieldGemPrice;
        return new StreakShieldResponse(ready, PositionProgressService.StreakShieldGemPrice, canBuy, gems,
            shields.Max(x => x.UsedOnDay));
    }

    /// <summary>Equips an already unlocked skin (persisted on the child across devices).</summary>
    [HttpPost("skins/{skinId}/equip")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SkinStateResponse>> EquipSkin(string skinId, CancellationToken ct = default)
    {
        var cid = User.ChildId();
        if (cid is null) return Forbid();

        var child = await db.Children.FirstOrDefaultAsync(c => c.Id == cid, ct);
        if (child is null) return Forbid();
        if (!child.OwnedSkins.Contains(skinId))
            return this.ProblemWithCode(ApiErrors.SkinNotUnlocked, "This skin is not unlocked yet.");

        child.SelectedSkin = skinId;
        child.ConcurrencyStamp = Guid.NewGuid();

        if (!await TrySaveAsync(ct))
            return this.ProblemWithCode(ApiErrors.ConcurrencyConflict, "Equipping conflicted with a concurrent action — please try again.");
        return await SkinStateAsync(cid.Value, ct);
    }

    /// <summary>Saves and catches a concurrency collision (token): false = collided, nothing committed.</summary>
    private async Task<bool> TrySaveAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
    }

    /// <summary>
    /// Family shop: active listings of the father, aggregated inventory and purchase history of the child.
    /// The purchase history is paged (<paramref name="purchaseSkip"/>/<paramref name="purchaseTake"/>), total
    /// count in the <c>X-Total-Count</c> header - a fixed <c>Take(50)</c> used to end the history silently
    /// (B-99).
    /// </summary>
    [HttpGet("shop")]
    [Tags("Student – Shop")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ShopViewResponse>> Shop(
        [FromQuery] int purchaseSkip = 0, [FromQuery] int purchaseTake = PagingExtensions.DefaultTake,
        CancellationToken ct = default)
    {
        var cid = User.ChildId();
        if (cid is null) return Forbid();
        return await ShopViewAsync(cid.Value, purchaseSkip, purchaseTake, ct);
    }

    /// <summary>
    /// Own unread praise from the supervisors (B-377), newest first, at most five, each with the sender's name. The
    /// overlay shows them once; the rest follow after <c>praise/seen</c>.
    /// </summary>
    [HttpGet("praise")]
    [Tags("Student – Praise")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<MyPraiseResponse>>> Praise(CancellationToken ct)
    {
        var cid = User.ChildId();
        if (cid is null) return Forbid();
        return await praise.UnreadAsync(cid.Value, ct);
    }

    /// <summary>
    /// Stamps the praise the overlay showed as seen ("Thanks!"). Only own, still unread praise is stamped: a foreign id is
    /// ignored, a second call keeps the first stamp.
    /// </summary>
    [HttpPost("praise/seen")]
    [Tags("Student – Praise")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> MarkPraiseSeen(MarkPraiseSeenDto dto, CancellationToken ct)
    {
        var cid = User.ChildId();
        if (cid is null) return Forbid();
        await praise.MarkSeenAsync(cid.Value, dto.Ids ?? [], time.GetUtcNow().UtcDateTime, ct);
        return NoContent();
    }

    /// <summary>
    /// Own penalties booked since the last confirmation (B-1692), oldest first, with their sum. Penalties are settled at
    /// login, so after a few missed days they arrive together; the start page shows them until the child confirms. No
    /// entries means nothing to show.
    /// </summary>
    [HttpGet("penalty-notice")]
    [Tags("Student – Points")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PenaltyNoticeResponse>> PenaltyNotice([FromServices] PenaltyNoticeService notices,
        CancellationToken ct)
    {
        var cid = User.ChildId();
        if (cid is null) return Forbid();
        return await notices.GetAsync(cid.Value, ct) is { } notice ? notice : NotFound();
    }

    /// <summary>
    /// Confirms the penalty notice up to the newest id it showed. A later penalty stays in the notice; a foreign or unknown
    /// id confirms nothing beyond the child's own penalties at or below it; the marker never moves back.
    /// </summary>
    [HttpPost("penalty-notice/seen")]
    [Tags("Student – Points")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> MarkPenaltyNoticeSeen(MarkPenaltyNoticeSeenDto dto,
        [FromServices] PenaltyNoticeService notices, CancellationToken ct)
    {
        var cid = User.ChildId();
        if (cid is null) return Forbid();
        await notices.MarkSeenAsync(cid.Value, dto.UpToEntryId, ct);
        return NoContent();
    }

    /// <summary>
    /// The verdict on the last learning day that owed a duty (B-5206): <c>allMet</c> when every task in force was met - the cue
    /// for the father's applause. 204 when that day had no duty to applaud. Stateless: the client remembers the day it clapped.
    /// </summary>
    [HttpGet("day-praise")]
    [Tags("Student – Points")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<DayPraiseResponse>> DayPraise([FromServices] DayPraiseService praiseService, CancellationToken ct)
    {
        var cid = User.ChildId();
        if (cid is null) return Forbid();
        return await praiseService.GetAsync(cid.Value, ct) is { } verdict ? verdict : NoContent();
    }

    /// <summary>
    /// Own savings goal (B-593): the pinned listing with the missing coins (from the real balance, debts included) and
    /// a forecast "at your pace, about N days". 204 when no goal is set. A goal whose listing was deactivated, deleted
    /// or left the child's shop stays readable with <c>available: false</c>.
    /// </summary>
    [HttpGet("savings-goal")]
    [Tags("Student – Shop")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<SavingsGoalResponse>> SavingsGoal(CancellationToken ct)
    {
        var cid = User.ChildId();
        if (cid is null) return Forbid();
        var goal = await savingsGoal.ReadAsync(cid.Value, time.GetUtcNow().UtcDateTime, ct);
        return goal is null ? NoContent() : goal;
    }

    /// <summary>
    /// Pins a listing of the own family shop as the savings goal; a second pin replaces the first. Books nothing.
    /// 404 for a listing the own shop does not offer (another family's, outside the audience, inactive).
    /// </summary>
    [HttpPut("savings-goal")]
    [Tags("Student – Shop")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SavingsGoalResponse>> SetSavingsGoal(SetSavingsGoalDto dto, CancellationToken ct)
    {
        var cid = User.ChildId();
        if (cid is null) return Forbid();
        var now = time.GetUtcNow().UtcDateTime;
        if (!await savingsGoal.SetAsync(cid.Value, dto.ListingId, now, ct)
            || await savingsGoal.ReadAsync(cid.Value, now, ct) is not { } goal)
            return this.ProblemWithCode(ApiErrors.NotFound, "Shop listing not found in your family shop.");
        return goal;
    }

    /// <summary>Removes the own savings goal (also one that is no longer available). Books nothing.</summary>
    [HttpDelete("savings-goal")]
    [Tags("Student – Shop")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ClearSavingsGoal(CancellationToken ct)
    {
        var cid = User.ChildId();
        if (cid is null) return Forbid();
        await savingsGoal.ClearAsync(cid.Value, ct);
        return NoContent();
    }

    /// <summary>
    /// Buys a family shop listing: coins/gems are debited immediately, the child's aggregated inventory
    /// for the associated article is increased by <c>UnitsPerPurchase</c>.
    /// </summary>
    [HttpPost("shop/listings/{listingId:int}/purchase")]
    [Tags("Student – Shop")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ShopViewResponse>> PurchaseShopListing(int listingId, CancellationToken ct = default)
    {
        var cid = User.ChildId();
        if (cid is null) return Forbid();

        // Settle open mandatory periods first: any penalty must reduce the coin balance BEFORE the funds check
        // applies - otherwise the child could dodge the stick by buying quickly.
        await classTestPrep.ReconcileAsync(cid.Value, learningDay.Today, ct); // B-752: as on login, before the settlement
        await progress.SettleClosedPeriodsAsync(cid.Value, learningDay.Today, ct);
        await homework.SettleAsync(cid.Value, learningDay.Today, ct); // B-760: the homework penalty, for the same reason
        await studyTime.SettleAsync(cid.Value, learningDay.Today, ct); // B-5212: likewise the minimum-time penalty

        var result = await shop.PurchaseAsync(cid.Value, listingId, time.GetUtcNow().UtcDateTime, ct);
        return result.Error switch
        {
            // The freshly bought item sorts first anyway (Owned-first, then newest) - the first page is right.
            ShopService.ShopError.None => await ShopViewAsync(cid.Value, 0, PagingExtensions.DefaultTake, ct),
            ShopService.ShopError.NotFound => this.ProblemWithCode(ShopService.ToApiError(result.Error), "Shop listing not found."),
            ShopService.ShopError.ListingInactive => this.ProblemWithCode(ShopService.ToApiError(result.Error), "This shop listing is no longer available."),
            ShopService.ShopError.InsufficientStock => this.ProblemWithCode(ShopService.ToApiError(result.Error), "This shop listing is out of stock."),
            ShopService.ShopError.InsufficientCoins => this.ProblemWithCode(ShopService.ToApiError(result.Error), "Not enough coins for this shop listing."),
            ShopService.ShopError.InsufficientGems => this.ProblemWithCode(ShopService.ToApiError(result.Error), "Not enough gems for this shop listing."),
            _ => this.ProblemWithCode(ShopService.ToApiError(result.Error), "Purchase conflicted with a concurrent action — please try again."),
        };
    }

    /// <summary>
    /// Own aggregated inventory: the total available quantity per article type (only what is &gt; 0).
    /// Counterpart to the activation <c>POST</c> and the father view (<c>children/{childId}/shop/inventory</c>);
    /// the same data is also available bundled in <c>GET me/shop</c>.
    /// </summary>
    /// <param name="skip">Number of entries skipped (offset, default 0).</param>
    /// <param name="take">Maximum entries (1..500). Total count in the <c>X-Total-Count</c> header.</param>
    /// <param name="ct">Cancellation token.</param>
    [HttpGet("shop/inventory")]
    [Tags("Student – Shop")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<MyInventoryItemResponse>>> MyInventory(
        [FromQuery] int skip = 0, [FromQuery] int take = PagingExtensions.DefaultTake,
        CancellationToken ct = default)
    {
        var cid = User.ChildId();
        if (cid is null) return Forbid();

        // From the snapshot, not from the navigation: paid units survive the deletion of the article (FK
        // SetNull), and `ShopArticle!.ArticleNumber` would then be NULL - the sort would silently have pulled
        // the position to the front and the display would be nameless.
        return await db.ChildInventories.AsNoTracking()
            .Where(i => i.ChildId == cid && i.Quantity > 0)
            .OrderBy(i => i.ArticleNumber)
            .Select(i => new MyInventoryItemResponse(
                i.ShopArticleId, i.ArticleNumber, i.ArticleTitle,
                i.UnitType, i.ActionType, i.Quantity))
            .ToPagedListAsync(Response, skip, take, ct);
    }

    /// <summary>
    /// Submits an activation request: the child wants to consume <c>quantity</c> units of the article.
    /// The father approves or rejects; the inventory is only reduced on approval.
    /// </summary>
    [HttpPost("shop/inventory/{articleId:int}/activate")]
    [Tags("Student – Shop")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MyActivationResponse>> RequestActivation(
        int articleId, [FromBody] ActivateDto dto, CancellationToken ct = default)
    {
        var cid = User.ChildId();
        if (cid is null) return Forbid();
        if (dto.Quantity <= 0) return this.ProblemWithCode(ApiErrors.ValidationError, "Quantity must be at least 1.");

        var result = await shop.RequestActivationAsync(cid.Value, articleId, dto.Quantity, time.GetUtcNow().UtcDateTime, ct);
        return result.Error switch
        {
            ShopService.ShopError.None => MapActivation(result.Value!),
            ShopService.ShopError.NotFound => this.ProblemWithCode(ShopService.ToApiError(result.Error), "Article not found in your family shop."),
            ShopService.ShopError.InsufficientInventory => this.ProblemWithCode(ShopService.ToApiError(result.Error), "Not enough units in your inventory."),
            ShopService.ShopError.InvalidQuantity => this.ProblemWithCode(ShopService.ToApiError(result.Error), "Quantity must be at least 1."),
            _ => this.ProblemWithCode(ShopService.ToApiError(result.Error), "The activation request could not be saved — please try again."),
        };
    }


    /// <summary>Own activation requests (newest first), optionally filtered by status.</summary>
    [HttpGet("shop/activations")]
    [Tags("Student – Shop")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<MyActivationResponse>>> MyActivations(
        [FromQuery] ActivationRequestStatus? status,
        [FromQuery] int skip = 0, [FromQuery] int take = PagingExtensions.DefaultTake,
        CancellationToken ct = default)
    {
        var cid = User.ChildId();
        if (cid is null) return Forbid();

        var query = db.ActivationRequests.AsNoTracking().Where(r => r.ChildId == cid);
        if (status is not null) query = query.Where(r => r.Status == status);

        // Same rule as the purchase history below (B-113): the order must not move under approve/reject,
        // and two requests within the same second need a tiebreaker or repeated page reads could disagree.
        return await query
            .OrderByDescending(r => r.RequestedAt).ThenByDescending(r => r.Id)
            .Select(r => MapActivation(r))
            .ToPagedListAsync(Response, skip, take, ct);
    }

    private static MyActivationResponse MapActivation(ActivationRequest r) =>
        new(r.Id, r.ShopArticleId, r.ArticleTitle, r.UnitType, r.ActionType,
            r.RequestedQuantity, r.Status, r.RequestedAt, r.ClosedAt, r.RequestedBy);

    private async Task<ShopViewResponse> ShopViewAsync(int childId, int purchaseSkip, int purchaseTake, CancellationToken ct)
    {
        var balances = await wallet.BalancesAsync(childId, ct);
        var now = time.GetUtcNow().UtcDateTime;

        // The child's shared shop view: listings of ALL its supervisors.
        var listings = await shop.ListingsForStudentAsync(childId, activeOnly: true, persist: true, now, ct);
        var available = listings
            .OrderBy(v => v.Listing.ShopArticle!.ArticleNumber).ThenBy(v => v.Listing.Id)
            .Select(v =>
            {
                var l = v.Listing;
                var art = l.ShopArticle!;
                var title = string.IsNullOrWhiteSpace(l.Title) ? art.Title : l.Title;
                // The child's OWN stock decides (B-645): a sibling's remaining stock does not make it buyable.
                return new ShopListingResponse(
                    l.Id, art.Id, art.ArticleNumber, art.Title, art.UnitType, art.ActionType,
                    title, l.Description, l.CoinPrice, l.GemPrice, l.UnitsPerPurchase, v.CurrentStock,
                    v.CurrentStock > 0 && balances.Coins >= l.CoinPrice && balances.Gems >= l.GemPrice,
                    v.NextRefillAtUtc);
            })
            .ToList();

        // As in `MyInventory`: the snapshot carries the display, which makes the `Include` obsolete.
        var inventory = await db.ChildInventories.AsNoTracking()
            .Where(i => i.ChildId == childId && i.Quantity > 0)
            .OrderBy(i => i.ArticleNumber)
            .Select(i => new MyInventoryItemResponse(
                i.ShopArticleId, i.ArticleNumber, i.ArticleTitle,
                i.UnitType, i.ActionType, i.Quantity))
            .ToListAsync(ct);

        // Paged instead of a fixed cutoff (B-99): the history otherwise ended silently once a child had
        // bought enough - X-Total-Count lets the frontend show "51 of 137" and load the rest.
        // The ordering must not be able to MOVE a row (B-110): offset paging is only sound over a stable
        // sequence, and grouping cancelled purchases last did exactly that - a cancellation between two
        // page requests shifted everything behind it forward and skipped a row for good. Purchase time is
        // immutable; the client marks cancellations with a pill instead of a position.
        var purchases = await db.ShopPurchases.AsNoTracking()
            .Where(p => p.ChildId == childId)
            .OrderByDescending(p => p.PurchasedAt).ThenByDescending(p => p.Id)
            .Select(p => new MyShopPurchaseResponse(
                p.Id, p.ShopListingId, p.ArticleNumber, p.Title,
                p.CoinPrice, p.GemPrice, p.UnitsPerPurchase, p.Status, p.PurchasedAt, p.ClosedAt))
            .ToPagedListAsync(Response, purchaseSkip, purchaseTake, ct);

        return new ShopViewResponse(balances.Coins, balances.Gems, available, inventory, purchases);
    }

    private async Task<SkinStateResponse> SkinStateAsync(int childId, CancellationToken ct)
    {
        var child = await db.Children.AsNoTracking().FirstAsync(c => c.Id == childId, ct);
        var gems = await wallet.GemsAsync(childId, ct);
        return new SkinStateResponse(gems, child.SelectedSkin, child.OwnedSkins);
    }
}
