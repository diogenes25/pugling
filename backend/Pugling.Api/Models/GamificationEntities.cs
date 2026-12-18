namespace Pugling.Api.Models;

// The motivation tier above the individual bonuses: missions (time-bound, repeatable goals) and awards
// (permanent milestones). Both measure the same progress metrics over a child's activity (see
// Services.MetricsService) and pay out through ChildPointsEntry.

// ProgressMetric/MissionPeriod/UnitType/ActionType/ShopRefillKind/ShopPurchaseStatus/
// ActivationRequestStatus live in the contract project (Pugling.Contracts).

/// <summary>
/// A goal defined by the supervisor for a child (daily/weekly/one-off goal). If the child reaches the
/// <see cref="Target"/> mark of the <see cref="Metric"/> within the respective period, it yields
/// <see cref="RewardPoints"/> once. Sensible templates are seeded but can be edited/deleted freely.
/// </summary>
public class Mission
{
    public int Id { get; set; }
    public int ChildId { get; set; }
    public Child? Child { get; set; }
    public string Title { get; set; } = "";
    public ProgressMetric Metric { get; set; }
    /// <summary>Value of the metric to be reached within the period.</summary>
    public int Target { get; set; }
    public MissionPeriod Period { get; set; }
    /// <summary>Reward on completion (once per period).</summary>
    public int RewardPoints { get; set; }
    public bool Active { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Records the one-off reward of a mission per period (idempotent, guards against double awarding).
/// <para>
/// The period is <b>(<see cref="Period"/>, <see cref="PeriodStart"/>)</b>. As with
/// <see cref="PositionGoalReward"/>, the kind is a <b>snapshot</b> of the mission: without it a switch
/// from daily to weekly would count the reward for a Monday as the reward of the week starting on it.
/// For <see cref="MissionPeriod.OneOff"/> there is no period – then <see cref="PeriodStart"/> is
/// <c>null</c>, and exactly that NULL is the discriminator of the two filtered unique indexes
/// (SQLite treats NULLs as distinct; a single unique index over a nullable column would <b>not</b> hold
/// the invariant – which is what made the former text key attractive).
/// </para>
/// </summary>
public class MissionAward
{
    public int Id { get; set; }
    public int MissionId { get; set; }
    public Mission? Mission { get; set; }
    /// <summary>Period kind at the time of the ledger entry (snapshot – see the class documentation).</summary>
    public MissionPeriod Period { get; set; }
    /// <summary>First day of the period (the day, or the week's Monday); <c>null</c> for <see cref="MissionPeriod.OneOff"/>.</summary>
    public DateOnly? PeriodStart { get; set; }
    public int Points { get; set; }
    public DateTime AwardedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// An award (badge) defined by the supervisor for a child: granted once from <see cref="Threshold"/> of
/// the <see cref="Metric"/> onwards (counted lifelong, or as the current streak), with an emoji icon and
/// an optional points reward. Duolingo-style milestones, freely configurable.
/// </summary>
public class Achievement
{
    public int Id { get; set; }
    public int ChildId { get; set; }
    public Child? Child { get; set; }
    public string Title { get; set; } = "";
    /// <summary>Emoji or similar for the badge display (e.g. "🔥").</summary>
    public string? Icon { get; set; }
    public ProgressMetric Metric { get; set; }
    /// <summary>Threshold from which the award is reached.</summary>
    public int Threshold { get; set; }
    /// <summary>Optional points reward on reaching it (0 = badge only).</summary>
    public int RewardPoints { get; set; }
    public bool Active { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>Records when a child reached an award (exactly once, idempotent).</summary>
public class AchievementAward
{
    public int Id { get; set; }
    public int AchievementId { get; set; }
    public Achievement? Achievement { get; set; }
    public int Points { get; set; }
    public DateTime EarnedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Records that a child reached one rung of the system-wide award ladder (<c>AchievementLadder</c>, B-221). The
/// ladder itself lives in code, not in a table: it applies to every child without a seed the supervisor could delete.
/// Only reaching a rung is stored, exactly once per (child, metric, threshold), and it is never taken back - a broken
/// streak does not cost an earned rung. <see cref="Threshold"/> is a snapshot, so a later ladder change keeps the
/// history readable. A rung pays no points.
/// </summary>
public class LadderAward
{
    public int Id { get; set; }
    public int ChildId { get; set; }
    public Child? Child { get; set; }
    public ProgressMetric Metric { get; set; }
    public int Threshold { get; set; }
    public DateTime EarnedAt { get; set; }
}

/// <summary>
/// Records the one-off daily reward box for a fully met day (all of the child's mandatory plan-position
/// goals reached) - the positive counterpart to <see cref="PositionGoalPenalty"/>. A unique index on
/// <c>(ChildId, Day)</c> guarantees the lazy evaluation at the practice/test-completion seams never grants
/// a second box on the same calendar day, exactly as <see cref="PositionGoalReward"/> does per position.
/// <see cref="StreakAtClaim"/> is a snapshot of the consecutive-fully-met-days streak at award time, so the
/// history stays traceable even as the (recomputed) live streak moves on. Deliberately coins/gems only -
/// no skin-drop rarity concept exists yet (see B-105). Earning and booking are two steps (B-527): the claim holds
/// the draw, the ledger rows follow only when the child opens the chest (<see cref="OpenedAt"/>).
/// </summary>
public class DailyBoxClaim
{
    public int Id { get; set; }
    public int ChildId { get; set; }
    public Child? Child { get; set; }
    public DateOnly Day { get; set; }
    public int CoinsAwarded { get; set; }
    public int GemsAwarded { get; set; }
    /// <summary>Consecutive fully-met days up to and including <see cref="Day"/> (streak snapshot).</summary>
    public int StreakAtClaim { get; set; }
    public DateTime AwardedAt { get; set; } = DateTime.UtcNow;
    /// <summary>
    /// When the child opened the chest and the draw was booked to the ledger (B-527); <c>null</c> while it waits.
    /// The draw is fixed at award time, so the streak of the earning day pays, not the day of opening.
    /// </summary>
    public DateTime? OpenedAt { get; set; }
}

/// <summary>
/// One run of the bonus training: a child plays one catalog exercise of its current topic beyond the day's duty
/// for extra coins. The run is created on start, so an open run is resumed with the same questions - the child cannot
/// open it, look at the questions, leave and come back to a fresh draw. Every completed run of the same exercise on the
/// same <see cref="Day"/> halves the worth of the next (B-538). A vocabulary exercise counts its completed runs as
/// <see cref="Pass"/>: each one asks in a harder <see cref="Form"/>. At most one open run per (child, exercise), held by a filtered unique
/// index. Independent of the plan: it moves no Leitner box and no plan goal.
/// </summary>
public class ExtraTrainingRun
{
    public int Id { get; set; }
    public int ChildId { get; set; }
    public Child? Child { get; set; }
    public int ExerciseId { get; set; }
    public Exercise? Exercise { get; set; }
    /// <summary>Calendar day (UTC) the run was started on, moved to the submit day on submit - the day its coins count against the cap.</summary>
    public DateOnly Day { get; set; }
    /// <summary>Number of completed runs of the same exercise before this one (0 = first run).</summary>
    public int Pass { get; set; }
    /// <summary>The form the run asks in, frozen at start so a resumed run does not change its questions.</summary>
    public ExtraForm Form { get; set; }
    /// <summary>The exercise-type stage the form maps to, frozen at start like <see cref="Form"/>.</summary>
    public int Stage { get; set; }
    public DateTime StartedAt { get; set; }
    /// <summary>Set on submit; <c>null</c> while the run waits for its answers.</summary>
    public DateTime? CompletedAt { get; set; }
    public int ItemCount { get; set; }
    /// <summary>
    /// Fingerprint of the graded content at start (B-545): config and per item prompt, answer, accepted answers, gap and
    /// item id. A run whose exercise changed since is discarded, not graded against the new key. <c>null</c> for runs
    /// started before the column existed - they are graded as before.
    /// </summary>
    public string? ContentHash { get; set; }
    public int CorrectCount { get; set; }
    public int CoinsAwarded { get; set; }
    /// <summary>
    /// Played by a supervisor in the "view as child" mode (B-5203) instead of the child; hidden from every reader by a
    /// global query filter, like <see cref="PracticeSession.Impersonated"/>. Only the play service loads it on purpose.
    /// </summary>
    public bool Impersonated { get; set; }
    /// <summary>The account of the view that played an <see cref="Impersonated"/> run (each view resumes only its own); no foreign key, like <see cref="PracticeSession.ImpersonatorAccountId"/>.</summary>
    public int? ImpersonatorAccountId { get; set; }
}

/// <summary>
/// One level of the tower game "Vokabel-Türme" (B-851). The words are frozen as <see cref="TowerGameRunItem"/>s at start,
/// so the server - not the client - knows which towers a level holds and how many of them the child solved. The play
/// time is counted from heartbeats, clamped per beat, so an app left open in the background does not eat the limit
/// and a forged beat cannot fake an hour; the coins are booked on <see cref="EndedAt"/> by the server's own count.
/// </summary>
public class TowerGameRun
{
    public int Id { get; set; }
    public int ChildId { get; set; }
    public Child? Child { get; set; }
    /// <summary>
    /// The position the run plays; <c>null</c> for a free run (B-5216): its words come from the child's own learning state,
    /// frozen in <see cref="Items"/>, and it counts toward no position's levels.
    /// </summary>
    public int? PlanPositionId { get; set; }
    public PlanPosition? PlanPosition { get; set; }
    /// <summary>Learning day the run was started on - the day its play time counts against.</summary>
    public DateOnly Day { get; set; }
    public DateTime StartedAt { get; set; }
    /// <summary>Last heartbeat (or the start): the next beat adds at most the clamp since this point.</summary>
    public DateTime LastBeatAt { get; set; }
    /// <summary>Play time counted from heartbeats.</summary>
    public int PlayedSeconds { get; set; }
    /// <summary>Set by the end call; <c>null</c> while the level runs.</summary>
    public DateTime? EndedAt { get; set; }
    /// <summary>Whether the server counted enough solved towers when the run ended.</summary>
    public bool Won { get; set; }
    public int CoinsAwarded { get; set; }
    /// <summary>Assignments the server graded in this run, right or wrong (B-852); 0 for runs from before the counter.</summary>
    public int Assignments { get; set; }
    /// <summary>The right ones among <see cref="Assignments"/>; with them the hit rate of a level that can meet a duty.</summary>
    public int Hits { get; set; }
    /// <summary>The wave the app reported at the end, cut to what the counted play time makes plausible; 0 while the run is open.</summary>
    public int Wave { get; set; }
    /// <summary>Trophies the run earned, booked at the end by the server's count; the child's total is the sum over its runs.</summary>
    public int Trophies { get; set; }
    public List<TowerGameRunItem> Items { get; set; } = [];
}

/// <summary>One word of a tower-game run, frozen at start in tower order; <see cref="SolvedAt"/> marks its tower as solved.</summary>
public class TowerGameRunItem
{
    public int Id { get; set; }
    public int RunId { get; set; }
    public TowerGameRun? Run { get; set; }
    public int ExerciseItemId { get; set; }
    public ExerciseItem? ExerciseItem { get; set; }
    public int Order { get; set; }
    public DateTime? SolvedAt { get; set; }
    /// <summary>
    /// What the word was worth when the run started (<c>TowerGameService.WordValue</c>, 1 to 3), frozen here so the
    /// trophies of the run follow the learning state at its start and not the boxes the run itself moved.
    /// </summary>
    public int Value { get; set; }
    /// <summary>
    /// The tower place (0 to <c>TowerGameService.MaxTowerPlaces</c>-1) whose tower received the word with its first correct
    /// assignment (B-1159); <c>null</c> while the word is unsolved or went to the castle. The first place wins, so a client
    /// can name a place for a word it solved, but never count the same word for a second tower.
    /// </summary>
    public int? Slot { get; set; }
    /// <summary>When a passed upgrade of <see cref="Slot"/> used the word up; <c>null</c> while it still counts for the next one.</summary>
    public DateTime? ConsumedAt { get; set; }
}

/// <summary>
/// A writing round that upgrades one tower of a run (B-1159): the child writes the words the tower received, one after
/// the other in a frozen random order, and the round passes once the points reach the goal. It lives on the server, not
/// in a sealed client state, so an old state cannot be replayed; one open round per run (filtered unique index), and
/// <see cref="ConcurrencyStamp"/> keeps a double tap from grading the same word twice.
/// </summary>
public class TowerUpgradeRound
{
    public int Id { get; set; }
    public int RunId { get; set; }
    public TowerGameRun? Run { get; set; }
    /// <summary>The tower place being upgraded.</summary>
    public int Slot { get; set; }
    public DateTime StartedAt { get; set; }
    /// <summary>Set when the round passed, failed or was left; <c>null</c> while it runs.</summary>
    public DateTime? EndedAt { get; set; }
    /// <summary>Whether the round reached the goal; a passed round raises the tower one level.</summary>
    public bool Succeeded { get; set; }
    public int Points { get; set; }
    public Guid ConcurrencyStamp { get; set; } = Guid.NewGuid();
    public List<TowerUpgradeWord> Words { get; set; } = [];
}

/// <summary>One word of a writing round, in the order it is asked; answered exactly once (a miss ends the word, B-1159 decision 4).</summary>
public class TowerUpgradeWord
{
    public int Id { get; set; }
    public int RoundId { get; set; }
    public TowerUpgradeRound? Round { get; set; }
    public int RunItemId { get; set; }
    public TowerGameRunItem? RunItem { get; set; }
    public int Order { get; set; }
    /// <summary>The help the child chose before answering; it decides what a right answer is worth.</summary>
    public TowerUpgradeEase Ease { get; set; }
    public DateTime? AnsweredAt { get; set; }
    public bool Correct { get; set; }
    public int Points { get; set; }
}

/// <summary>
/// A step of the tower game's trophy path the child reached: the gems are booked once, and the unique index on
/// <c>(ChildId, Trophies)</c> keeps two parallel run ends from paying the same step twice.
/// </summary>
public class TowerTrophyReward
{
    public int Id { get; set; }
    public int ChildId { get; set; }
    public Child? Child { get; set; }
    /// <summary>The step's threshold in lifetime trophies - a snapshot, so a later change of the path re-pays nothing.</summary>
    public int Trophies { get; set; }
    public int Gems { get; set; }
    public DateTime AwardedAt { get; set; }
}

/// <summary>
/// The tower game's chest of one day, opened by the child once it was full. The unique index on <c>(ChildId, Day)</c>
/// makes it one chest per day; a day without a row simply had no chest opened.
/// </summary>
public class TowerGameChest
{
    public int Id { get; set; }
    public int ChildId { get; set; }
    public Child? Child { get; set; }
    public DateOnly Day { get; set; }
    public int Gems { get; set; }
    public DateTime OpenedAt { get; set; }
}

/// <summary>
/// One mixed review round (B-764): the cards due across all of the child's playable Leitner positions, frozen at start
/// as <see cref="MixedReviewCard"/>s so a resumed round asks the same cards. Voluntary like the bonus training and behind
/// its lock; it creates no practice session, so it meets no goal and misses none. At most one open round per child,
/// held by a filtered unique index; a round left open from an earlier day is drawn afresh.
/// </summary>
public class MixedReviewRun
{
    public int Id { get; set; }
    public int ChildId { get; set; }
    public Child? Child { get; set; }
    /// <summary>Learning day the round was drawn on: its cards were due on that day, and its coins count against that day's cap.</summary>
    public DateOnly Day { get; set; }
    public DateTime StartedAt { get; set; }
    /// <summary>Set on submit; <c>null</c> while the round waits for its answers.</summary>
    public DateTime? CompletedAt { get; set; }
    public int CorrectCount { get; set; }
    /// <summary>Coins booked for the round - part of the bonus cap the bonus training shares (B-765).</summary>
    public int CoinsAwarded { get; set; }
    /// <summary>
    /// Played by a supervisor in the "view as child" mode (B-5203) instead of the child; hidden from every reader by a
    /// global query filter, like <see cref="PracticeSession.Impersonated"/>. Only the play service loads it on purpose.
    /// </summary>
    public bool Impersonated { get; set; }
    /// <summary>The account of the view that played an <see cref="Impersonated"/> run (each view resumes only its own); no foreign key, like <see cref="PracticeSession.ImpersonatorAccountId"/>.</summary>
    public int? ImpersonatorAccountId { get; set; }
    public List<MixedReviewCard> Cards { get; set; } = [];
}

/// <summary>
/// One card of a mixed review round: an item of the exercise a position played on the round's day, with the stage it is
/// asked at. Grading moves the Leitner box of exactly this position (B-765), never another position's of the same word.
/// </summary>
public class MixedReviewCard
{
    public int Id { get; set; }
    public int RunId { get; set; }
    public MixedReviewRun? Run { get; set; }
    public int PlanPositionId { get; set; }
    public PlanPosition? PlanPosition { get; set; }
    /// <summary>The exercise the position played on the round's day (B-848) - the key of its learning state.</summary>
    public int ExerciseId { get; set; }
    public Exercise? Exercise { get; set; }
    public int ItemIndex { get; set; }
    /// <summary>Place of the card in the round.</summary>
    public int Order { get; set; }
    /// <summary>The position's stage on the round's day, frozen at start (B-765 decision 2: never easier).</summary>
    public int Stage { get; set; }
    /// <summary>Fingerprint of the exercise content at start: a card whose exercise changed since is not graded.</summary>
    public string? ContentHash { get; set; }
    public string? GivenAnswer { get; set; }
    /// <summary>Set on submit; <c>null</c> while open, or when the card was skipped (no longer due, content changed).</summary>
    public bool? WasCorrect { get; set; }
    public int CoinsAwarded { get; set; }
}

// Note: the former "offer" system (Reward/RewardRedemption/OfferPeriod) was removed - the family shop
// (ShopArticle/ShopListing/ShopPurchase/ActivationRequest) is the only way coins are spent.
// The ledger kind PointKind.Reward remains only as a tombstone for historical entries.

/// <summary>
/// The supervisor's base catalog article. It defines the <em>kind</em> of article (e.g. "watching TV" with
/// <see cref="UnitType"/> minute and <see cref="ActionType"/> TV). Price and stock live in
/// <see cref="ShopListing"/>s – one article can have several listings on different terms.
/// Article numbers are unique within the family.
/// </summary>
public class ShopArticle
{
    public int Id { get; set; }
    public int AdultId { get; set; }
    public Adult? Adult { get; set; }
    /// <summary>Family-internal article number/SKU, unique per adult.</summary>
    public string ArticleNumber { get; set; } = "";
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    /// <summary>Unit of measure of the quantity (e.g. <see cref="UnitType.Minute"/> for TV time).</summary>
    public UnitType UnitType { get; set; }
    /// <summary>Action type (e.g. <see cref="ActionType.TV"/>); categorizes the article for the supervisor view.</summary>
    public ActionType ActionType { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<ShopListing> Listings { get; set; } = [];
}

/// <summary>
/// A purchasable listing for a <see cref="ShopArticle"/>. One article can have several listings with
/// different prices and quantities (e.g. "10 min TV for 50 coins" and "60 min TV for 250 coins").
/// <see cref="UnitsPerPurchase"/> states how many units (in the article's <see cref="UnitType"/>) one
/// purchase puts into the child's <see cref="ChildInventory"/>.
/// </summary>
public class ShopListing
{
    public int Id { get; set; }
    public int ShopArticleId { get; set; }
    public ShopArticle? ShopArticle { get; set; }
    /// <summary>Optional display title; if empty, the title of the owning article is used.</summary>
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    /// <summary>Price share in coins; may be 0 if gems are set.</summary>
    public int CoinPrice { get; set; }
    /// <summary>Price share in gems; may be 0 if coins are set.</summary>
    public int GemPrice { get; set; }
    /// <summary>Quantity (in the article's <see cref="UnitType"/>) per purchase, e.g. 30 for "30 minutes".</summary>
    public int UnitsPerPurchase { get; set; } = 1;
    public bool Active { get; set; } = true;
    /// <summary>
    /// Upper bound of every child's own stock: refills never raise it above this, and a new child starts here minus
    /// its own purchases of the current period. With <see cref="ShopRefillKind.None"/> it is only the start value.
    /// </summary>
    public int MaxStock { get; set; }
    /// <summary>
    /// Units added per due refill instant, capped at <see cref="MaxStock"/>. Equal to <see cref="MaxStock"/> means
    /// "whatever was left expires"; smaller lets a child save up (e.g. +4 per month up to 8).
    /// </summary>
    public int RefillQuantity { get; set; }
    public ShopRefillKind RefillKind { get; set; } = ShopRefillKind.None;
    /// <summary>Optional one-off refill instant (UTC) for <see cref="ShopRefillKind.Once"/>.</summary>
    public DateTime? RefillAtUtc { get; set; }
    /// <summary>Optional weekday for <see cref="ShopRefillKind.Weekly"/>.</summary>
    public DayOfWeek? RefillDayOfWeek { get; set; }
    /// <summary>Concurrency stamp for the listing's master data; the stock carries its own on <see cref="ShopListingStock"/>.</summary>
    public Guid ConcurrencyStamp { get; set; } = Guid.NewGuid();
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Each child's own stock (B-645): one sibling's purchase never empties the listing for the other.</summary>
    public List<ShopListingStock> Stocks { get; set; } = [];
    /// <summary>
    /// The children this listing is meant for; empty means every child linked to the issuer. A child outside the
    /// audience neither sees nor buys the listing – that is how two sons get different pocket money.
    /// </summary>
    public List<ShopListingAudience> Audience { get; set; } = [];
}

/// <summary>
/// One child's own stock of a <see cref="ShopListing"/> (B-645). Created lazily on the first read or purchase by the
/// start rule in <c>ShopRefillSchedule.StartStock</c>; kept when the child leaves the audience, so its history stays.
/// </summary>
public class ShopListingStock
{
    public int Id { get; set; }
    public int ShopListingId { get; set; }
    public ShopListing? ShopListing { get; set; }
    public int ChildId { get; set; }
    public Child? Child { get; set; }
    /// <summary>Units this child can still buy now.</summary>
    public int CurrentStock { get; set; }
    /// <summary>Last refill applied to this child's stock; due refill instants are counted from here.</summary>
    public DateTime? LastRefilledAtUtc { get; set; }
    /// <summary>Concurrency stamp: two parallel purchases (or refills) must not overdraw this child's stock.</summary>
    public Guid ConcurrencyStamp { get; set; } = Guid.NewGuid();
}

/// <summary>Join row: the <see cref="ShopListing"/> is meant for this child (B-645, decision 12).</summary>
public class ShopListingAudience
{
    public int ShopListingId { get; set; }
    public ShopListing? ShopListing { get; set; }
    public int ChildId { get; set; }
    public Child? Child { get; set; }
}

/// <summary>
/// A child's aggregated inventory for one <see cref="ShopArticle"/>. Several purchases of the same article
/// (through different <see cref="ShopListing"/>s or at different times) add up here. The child can raise
/// activation requests against this stock.
/// <para>
/// <b>Paid units are money and therefore survive catalog maintenance.</b> That is why the article
/// reference is optional (FK <c>SetNull</c>) and the display-bearing fields sit next to it as a
/// <b>snapshot</b> – the same pattern as in <see cref="ShopPurchase"/> and <see cref="ActivationRequest"/>.
/// Previously deleting an article cascaded down to here and destroyed purchased, not yet consumed units
/// while the purchase record remained next to it via <c>SetNull</c>: a receipt without any value behind it.
/// </para>
/// </summary>
public class ChildInventory
{
    public int Id { get; set; }
    public int ChildId { get; set; }
    public Child? Child { get; set; }
    /// <summary>Reference to the article; set to null if the article is deleted later.</summary>
    public int? ShopArticleId { get; set; }
    public ShopArticle? ShopArticle { get; set; }
    /// <summary>
    /// Issuing supervisor (snapshot from <c>ShopArticle.AdultId</c>). It carries the supervisor view once
    /// the article is deleted – that view used to filter through <c>ShopArticle.AdultId</c> and would have
    /// made the position invisible, which is as good as deleted.
    /// </summary>
    public int SupervisorId { get; set; }
    // Snapshots (the stock stays readable and sortable even after the article is deleted)
    /// <summary>Article number at the time of purchase; it is also the sort key of both inventory views.</summary>
    public string ArticleNumber { get; set; } = "";
    public string ArticleTitle { get; set; } = "";
    /// <summary>Unit of measure of the quantity (e.g. <see cref="UnitType.Minute"/>).</summary>
    public UnitType UnitType { get; set; }
    /// <summary>Action type (e.g. <see cref="ActionType.TV"/>).</summary>
    public ActionType ActionType { get; set; }
    /// <summary>Total quantity available in the article's unit (e.g. 120 minutes of TV).</summary>
    public int Quantity { get; set; }
    /// <summary>Concurrency stamp: prevents simultaneous activations from overdrawing the stock.</summary>
    public Guid ConcurrencyStamp { get; set; } = Guid.NewGuid();
}

/// <summary>
/// Historical purchase entry for a <see cref="ShopListing"/>. Article number, title, prices and
/// <see cref="UnitsPerPurchase"/> are stored as a snapshot so the purchase history stays stable when the
/// supervisor later changes or deletes the listing.
/// </summary>
public class ShopPurchase
{
    public int Id { get; set; }
    public int ChildId { get; set; }
    public Child? Child { get; set; }
    /// <summary>Reference to the listing; set to null if the listing is deleted later.</summary>
    public int? ShopListingId { get; set; }
    public ShopListing? ShopListing { get; set; }
    /// <summary>Issuing supervisor (snapshot from <c>ShopArticle.AdultId</c>): only they can cancel it.</summary>
    public int SupervisorId { get; set; }
    // Snapshots (a stable purchase history even after the listing changes or is deleted)
    public string ArticleNumber { get; set; } = "";
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public int CoinPrice { get; set; }
    public int GemPrice { get; set; }
    /// <summary>Quantity the inventory was increased by on purchase (snapshot of <see cref="ShopListing.UnitsPerPurchase"/>).</summary>
    public int UnitsPerPurchase { get; set; } = 1;
    public ShopPurchaseStatus Status { get; set; } = ShopPurchaseStatus.Owned;
    public DateTime PurchasedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ClosedAt { get; set; }
    /// <summary>Concurrency stamp for cancelling, so a purchase is closed only once.</summary>
    public Guid ConcurrencyStamp { get; set; } = Guid.NewGuid();
}

/// <summary>
/// The child's activation request: it wants to consume <see cref="RequestedQuantity"/> units from its
/// aggregated inventory (<see cref="ChildInventory"/>). The supervisor approves or rejects; the inventory
/// is only reduced on approval. Title and unit are kept as a snapshot so the request history stays
/// readable even after the article is deleted.
/// </summary>
public class ActivationRequest
{
    public int Id { get; set; }
    public int ChildId { get; set; }
    public Child? Child { get; set; }
    /// <summary>Reference to the article; set to null if the article is deleted later.</summary>
    public int? ShopArticleId { get; set; }
    public ShopArticle? ShopArticle { get; set; }
    /// <summary>Issuing supervisor (snapshot from <c>ShopArticle.AdultId</c>): only they approve/reject.</summary>
    public int SupervisorId { get; set; }
    /// <summary>Requested quantity in the article's unit (e.g. 10 minutes).</summary>
    public int RequestedQuantity { get; set; }
    public ActivationRequestStatus Status { get; set; } = ActivationRequestStatus.Pending;
    // Snapshots
    public string ArticleTitle { get; set; } = "";
    public UnitType UnitType { get; set; }
    public ActionType ActionType { get; set; }
    public DateTime RequestedAt { get; set; } = DateTime.UtcNow;
    /// <summary>Instant of the supervisor's decision (null while still open).</summary>
    public DateTime? ClosedAt { get; set; }
    /// <summary>
    /// Who opened it (B-665): the child, or the supervisor redeeming on its behalf - then it is approved at once and the
    /// child's list says so instead of showing an approval it never asked for.
    /// </summary>
    public ActivationRequester RequestedBy { get; set; } = ActivationRequester.Child;
}

/// <summary>
/// A short praise a supervisor sends a child (B-377): plain text without coins - the wallet stays untouched, a gift of
/// coins keeps its own path. The child sees unread praise once, with the sender's name, the next time it opens the app;
/// <see cref="SeenAt"/> is stamped when it closes the overlay, so "once" holds across devices.
/// </summary>
public class Praise
{
    public int Id { get; set; }
    public int ChildId { get; set; }
    public Child? Child { get; set; }
    /// <summary>The sending supervisor; each supervisor lists only his own praise (decision 7).</summary>
    public int SupervisorId { get; set; }
    public Adult? Supervisor { get; set; }
    /// <summary>Trimmed plain text, 1..<c>PraiseService.MaxTextLength</c> characters; rendered as text, never as markup.</summary>
    public string Text { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    /// <summary>When the child closed the overlay with "Thanks!"; <c>null</c> = unread. Set once, never overwritten.</summary>
    public DateTime? SeenAt { get; set; }
}

/// <summary>What an offline sync reports: a whole level, or one written answer.</summary>
public enum OfflineSyncKind
{
    /// <summary>A level played from the pack; it becomes a closed <see cref="TowerGameRun"/>.</summary>
    Level,
    /// <summary>One written answer for a word of the pack.</summary>
    Writing,
}

/// <summary>
/// The idempotency record of the offline sync (B-6102): one row per level or written answer a device reported, keyed by
/// the id the device made up. A second report with the same <see cref="ClientId"/> finds the row and books nothing;
/// the unique index (child, client id) also stops two parallel syncs from booking the same level twice.
/// </summary>
public class OfflineSyncRecord
{
    public int Id { get; set; }
    public int ChildId { get; set; }
    public Child? Child { get; set; }
    /// <summary>The device's own id of the level or answer (at most 64 characters).</summary>
    public string ClientId { get; set; } = "";
    public OfflineSyncKind Kind { get; set; }
    /// <summary>The nonce of the pack the report was played from.</summary>
    public string PackNonce { get; set; } = "";
    /// <summary>The run a reported level became; <c>null</c> for a written answer, or once a planner cutoff deleted the run.</summary>
    public int? TowerGameRunId { get; set; }
    public TowerGameRun? TowerGameRun { get; set; }
    public DateTime SyncedAt { get; set; }
}
