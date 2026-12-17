namespace Pugling.Api.Models;

// Admin area: people management.
//   Supervisor (Adult) >-< Student (Child) through SupervisorLink (a student can have several supervisors)
//   + points per child (one shared wallet across all supervisors).
// The learning content (TextbookSeries -> SeriesUnit -> Exercise, Subject optional on the series) sits separately in the shared learn catalog
// (see LearnEntities.cs).

// SupervisorRelation/Gender/PointKind live in the contract project (Pugling.Contracts).

/// <summary>
/// Supervision relation supervisor↔student. A student can have several supervisors (father, mother,
/// grandmother …); each of them runs their own family shop. The wallet stays <b>shared</b> – who redeems
/// is decided by the purchase (see <see cref="ShopPurchase"/> with its issuer snapshot), not by the money.
/// Replaces the former 1:1 binding <c>Child.AdultId</c>.
/// </summary>
public class SupervisorLink
{
    public int Id { get; set; }
    /// <summary>The supervising adult (today an <see cref="Adult"/> profile).</summary>
    public int SupervisorId { get; set; }
    public Adult? Supervisor { get; set; }
    /// <summary>The supervised learner (a <see cref="Child"/> profile).</summary>
    public int StudentId { get; set; }
    public Child? Student { get; set; }
    public SupervisorRelation Relation { get; set; } = SupervisorRelation.Father;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// An <b>adult</b>: the domain row behind every non-child role. Authorship
/// (<see cref="Exercise.AuthorAdultId"/>) and the RWX rights (<see cref="ExerciseGrant.CreatorId"/>)
/// hang on it.
///
/// <para>
/// The same row also carries a <b>teacher account</b> that supervises no child (see
/// docs/lehrer-konto-plan.md). Whether somebody supervises is not decided by the type but by the role of
/// their account (<see cref="AccountProfile"/>) and the <see cref="SupervisorLink"/>s. "Father" stays
/// correct where a father is actually meant – for instance in
/// <see cref="SupervisorRelation.Father"/> as the kinship.
/// </para>
/// </summary>
public class Adult
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? Email { get; set; }
    /// <summary>
    /// Platform superuser (break-glass): carries the additional <see cref="Auth.Roles.Admin"/> claim on
    /// login and thereby bypasses the RWX rights check on exercises (e.g. to edit orphaned, ownerless
    /// exercises). Deliberately not settable through the API – only via DB/seed (no self rights escalation).
    /// </summary>
    public bool IsAdmin { get; set; }
    /// <summary>
    /// Whether this adult gets the one-line Web Push digest of children who have not practised yet (B-3204, decision 3); off by
    /// default - a father opts in on his own profile.
    /// </summary>
    public bool PushDigest { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Students supervised by this supervisor (through <see cref="SupervisorLink"/>).</summary>
    public List<SupervisorLink> SupervisedLinks { get; set; } = new();
}

/// <summary>A learning child (student profile). Can have several supervisors (<see cref="SupervisorLinks"/>).</summary>
public class Child
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int? BirthYear { get; set; }
    /// <summary>Current grade (1–13). Drives the pre-filtering of matching exercises in the study plan assistant.</summary>
    public int? Grade { get; set; }
    /// <summary>The child's school type – filters out exercises in the assistant that are not meant for every school type.</summary>
    public SchoolTypes SchoolType { get; set; } = SchoolTypes.None;

    // --- Exercise-independent personal profile ---
    // These values describe the child, not its subject matter. They deliberately sit here (on the child) and
    // not on an exercise/plan, so that a later AI generator can derive an individual study plan from them:
    // hit the subject matter (Grade/SchoolType/textbooks) and embed it in topics the child cares about
    // (Interests). See wiki/09-llm-kochbuch.md.

    /// <summary>Gender (purely descriptive; persisted as a string, readable/stable).</summary>
    public Gender Gender { get; set; } = Gender.None;

    /// <summary>
    /// The child's free-form interests/preferences ("Brawl Stars", "Pokémon", "football"). They serve a
    /// later generator as themes the (fixed) subject matter is embedded into – they never change <i>what</i>
    /// is learned, only its dressing (cloze sentences, word problems, contexts). Stored as a JSON list
    /// (reassign in the controller, no in-place mutation – a missing ValueComparer is a pitfall otherwise).
    /// </summary>
    public List<string> Interests { get; set; } = [];

    /// <summary>Optional free text for everything unstructured a generator should know
    /// (learning difficulties, motivation hints). Deliberately free-form so it can be added to without a schema change.</summary>
    public string? ProfileNotes { get; set; }

    /// <summary>
    /// Most bonus-training coins this child may earn per day, set by the supervisor; <c>null</c> = the server default
    /// (<c>Gamification:ExtraTraining:DailyCoinCap</c>), 0 = the bonus training pays nothing.
    /// </summary>
    public int? BonusDailyCoinCap { get; set; }

    /// <summary>
    /// Minutes per day this child may play the tower game (B-851), set by the supervisor; <c>null</c> = the server default
    /// (<c>Gamification:TowerGame:MinutesPerDay</c>), 0 = the game is off. Keeps the game a supplement to practice.
    /// </summary>
    public int? TowerGameMinutesPerDay { get; set; }

    /// <summary>
    /// Coins an accepted homework books for this child (B-760), set by the supervisor; <c>null</c> = the server default
    /// (<c>Gamification:Homework:Coins</c>). Fixed per child, so the supervisor does no sums when accepting.
    /// </summary>
    public int? HomeworkCoins { get; set; }

    /// <summary>
    /// Coins a homework costs this child when nothing was handed in by its due day (B-760); <c>null</c> = the server default
    /// (<c>Gamification:Homework:PenaltyCoins</c>). A separate amount from the reward, like goal points and penalty of a position.
    /// </summary>
    public int? HomeworkPenaltyCoins { get; set; }

    /// <summary>
    /// Minutes of active practice this child owes in Pugling every day (B-5212), set by the supervisor; <c>null</c> = the server
    /// default (<c>Gamification:StudyTime:MinutesPerDay</c>), 0 = no minimum time. Only judged while the planner is enforced.
    /// </summary>
    public int? DailyStudyMinutes { get; set; }

    /// <summary>
    /// Coins a day under the minimum time costs this child (B-5212); <c>null</c> = the server default
    /// (<c>Gamification:StudyTime:PenaltyCoins</c>), 0 = the shortfall costs nothing.
    /// </summary>
    public int? StudyTimePenaltyCoins { get; set; }

    /// <summary>
    /// First learning day the minimum practice time is judged under the amounts in force (B-5212); <c>null</c> = from the day the
    /// planner was enforced. Moved forward whenever the supervisor changes the amounts, so a new minimum never bills a closed day,
    /// and set for every child that existed when the minimum arrived, so its arrival bills no day before it.
    /// </summary>
    public DateOnly? StudyTimeSince { get; set; }

    /// <summary>
    /// When the child's last practice heartbeat was credited (B-5212), across all its rounds: a beat credits at most the time
    /// since then, so idle or parallel rounds cannot add up to more than the wall clock. <c>null</c> = no beat yet.
    /// </summary>
    public DateTime? LastPracticeBeatAt { get; set; }

    // B-731: the supervisor's limits for the day planner (B-734). All five empty = the planner is not set up for this
    // child. The floors are never 0 and never above their ceiling (checked in the controller).

    /// <summary>Fewest duty tasks a day the planner may set (floor, at least 1).</summary>
    public int? DailyTasksMin { get; set; }
    /// <summary>Most duty tasks a day the planner may set (ceiling).</summary>
    public int? DailyTasksMax { get; set; }
    /// <summary>Fewest new words a day the planner may introduce (floor, at least 1).</summary>
    public int? DailyNewWordsMin { get; set; }
    /// <summary>Most new words a day the planner may introduce (ceiling).</summary>
    public int? DailyNewWordsMax { get; set; }
    /// <summary>Coins a missed duty task costs (0 = no penalty); booked by the planner's duty (B-736), not yet here.</summary>
    public int? PenaltyCoinsPerMissedTask { get; set; }

    /// <summary>Whether the day planner makes daily plans for the child (B-734); off until the supervisor switches it on.</summary>
    public PlannerMode PlannerMode { get; set; } = PlannerMode.Off;
    /// <summary>
    /// The learning day the planner was last switched on (B-734); <c>null</c> while it is off. A duty day from here on without a
    /// plan is reported to the supervisor as a day the server never ran - a day before it is not.
    /// </summary>
    public DateOnly? PlannerSince { get; set; }

    /// <summary>
    /// Learn-level experience points earned before the planner cutoff day (B-1880). The cutoff deletes the history the level is
    /// counted from, so it writes the child's whole total here first and the level reads it as a floor: the level never falls.
    /// 0 until a cutoff ran.
    /// </summary>
    public int LearnXpCarried { get; set; }

    /// <summary>
    /// Tower trophies earned before the planner cutoff day (B-1201). Trophies belong to runs and runs hang off positions, which the
    /// cutoff deletes; it books the sum of the deleted runs here first, and the child's trophy total is this plus the runs that
    /// remain - the trophy path never pays steps again, so the total must not fall below the steps already paid. 0 until a cutoff ran.
    /// </summary>
    public int TowerTrophiesCarried { get; set; }

    /// <summary>
    /// Weighted interests from the controlled taxonomy (including dislikes at a negative weight).
    /// Complements the free-form <see cref="Interests"/>, it does not replace it: free text is the language
    /// of the AI creator, referenced tags are the basis of the machine-driven image selection.
    /// </summary>
    public List<ChildInterest> InterestTags { get; set; } = [];

    /// <summary>
    /// Upper bound of image suitability for this child – the selection never returns an asset above it.
    /// Only the supervisor may raise it; the default is the strictest level.
    /// </summary>
    public ContentRating AllowedContentRating { get; set; } = ContentRating.Everyone;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// The family shop listing the child pinned as its savings goal (B-593); <c>null</c> = no goal, or the listing was
    /// deleted - then <see cref="SavingsGoalTitle"/> still names it. Only a pointer: the price is always read live from
    /// the listing, so a price the supervisor changes moves the goal too.
    /// </summary>
    public int? SavingsGoalListingId { get; set; }

    /// <summary>
    /// Snapshot of the goal's display title, kept only for the loss case: listings are deleted hard, and without it a
    /// deleted goal would look like "never set" instead of "no longer available" (B-593 decision 5).
    /// </summary>
    public string? SavingsGoalTitle { get; set; }

    /// <summary>
    /// The child's currently equipped skin (character). Persisted server-side so that the choice applies
    /// across devices instead of hanging on one device's localStorage.
    /// </summary>
    public string SelectedSkin { get; set; } = SkinCatalog.Default;

    /// <summary>
    /// Unlocked skins. The server is the source of truth for ownership so that a skin can only be
    /// unlocked after a real coin redemption (no client-side cheating).
    /// Stored as a JSON list (reassign in the controller, no in-place mutation).
    /// </summary>
    public List<string> OwnedSkins { get; set; } = [SkinCatalog.Default];

    /// <summary>
    /// Concurrency stamp: re-set on every skin purchase/equip and checked as the EF concurrency token.
    /// Prevents two parallel purchases (double click/retry) from both passing the funds check and
    /// debiting twice or overwriting the skin list – the loser then runs into a
    /// <c>DbUpdateConcurrencyException</c> (→ 409) instead of duplicating.
    /// </summary>
    public Guid ConcurrencyStamp { get; set; } = Guid.NewGuid();

    /// <summary>
    /// The newest penalty ledger entry the child has confirmed on the start page (B-1692). Penalties are booked lazily at the
    /// child's next login, so a few missed days land at once; the start page shows every later penalty until the child
    /// confirms it. Only ever moves forward. <c>null</c> = none confirmed yet.
    /// </summary>
    public int? PenaltyNoticeSeenUpTo { get; set; }

    public List<ChildPointsEntry> PointsEntries { get; set; } = new();

    /// <summary>Supervisors of this student (through <see cref="SupervisorLink"/>).</summary>
    public List<SupervisorLink> SupervisorLinks { get; set; } = new();

    /// <summary>Textbooks used by the child (exercise-independent profile, see <see cref="Textbook"/>).</summary>
    public List<Textbook> Textbooks { get; set; } = new();
}

/// <summary>
/// A textbook used by the child (exercise-independent profile). Records which work and which current
/// chapter the subject matter comes from – the basis a later generator derives "what is due right now"
/// from. <see cref="Title"/> + <see cref="CurrentChapter"/> can be matched against the free-text
/// <c>Exercise.Source</c> (e.g. "Green Line 3, Unit 4") to reuse existing exercises.
/// </summary>
public class Textbook
{
    public int Id { get; set; }
    /// <summary>The child the book is assigned to (cascade – disappears with the child).</summary>
    public int ChildId { get; set; }
    public Child? Child { get; set; }
    /// <summary>Title of the work, e.g. "Green Line 3".</summary>
    public string Title { get; set; } = "";
    /// <summary>Subject as free text, e.g. "Englisch" – the subject need not exist in the catalog.</summary>
    public string? SubjectName { get; set; }
    /// <summary>Optional catalog link to a <see cref="Subject"/> where an exact assignment is possible.</summary>
    public int? SubjectId { get; set; }
    public Subject? Subject { get; set; }
    /// <summary>Which grade the book is meant for.</summary>
    public int? Grade { get; set; }
    public string? Publisher { get; set; }
    public string? Isbn { get; set; }
    /// <summary>Current position in the book, e.g. "Unit 4 – Past Tense".</summary>
    public string? CurrentChapter { get; set; }

    /// <summary>
    /// Optional link to the cataloged <see cref="TextbookSeries"/>. Only it makes the question
    /// "which creator knows this material?" decidable (series match in the profile matching);
    /// <see cref="Title"/>/<see cref="Publisher"/> remain the fallback for uncataloged works.
    /// </summary>
    public int? SeriesId { get; set; }
    public TextbookSeries? Series { get; set; }
    /// <summary>
    /// The unit the child is currently working through – the structured form of <see cref="CurrentChapter"/>.
    /// Only with it does the creator know the unit's subject matter (topics/grammar/vocabulary) instead of
    /// just its name.
    /// </summary>
    public int? CurrentUnitId { get; set; }
    public SeriesUnit? CurrentUnit { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Catalog of the purchasable skins including their cost – the <b>server-side source of truth</b>. Costs
/// are never taken from the client; the frontend only supplies the visual representation
/// (emoji/gradient). The IDs must match the frontend catalog (<c>frontend/src/lib/skins.ts</c>).
/// </summary>
public static class SkinCatalog
{
    /// <summary>Free starter, unlocked from the beginning.</summary>
    public const string Default = "pug";

    /// <summary>Purchasable skins: ID → cost in gems (0 = free).</summary>
    public static readonly IReadOnlyDictionary<string, int> Costs = new Dictionary<string, int>
    {
        ["pug"] = 0,
        ["fox"] = 300,
        ["dragon"] = 800,
        ["robot"] = 1200,
        ["ninja"] = 2000,
    };

    /// <summary>Cost of a skin, or <c>null</c> if the ID is unknown.</summary>
    public static int? CostOf(string skinId) => Costs.TryGetValue(skinId, out var c) ? c : null;
}

/// <summary>A child's points ledger entry (positive = credited, negative = redeemed).</summary>
public class ChildPointsEntry
{
    public int Id { get; set; }
    public int ChildId { get; set; }
    public Child? Child { get; set; }
    public int Amount { get; set; }
    /// <summary>Category of the ledger entry (for reporting/capping the bonus sources).</summary>
    public PointKind Kind { get; set; } = PointKind.Base;
    public string Reason { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// The practice round whose request booked this entry (B-1154): the loot screen sums a round from these rows instead
    /// of a time window, which would mix in a second device, the tower or an opened chest. Stamped at the save
    /// (<c>LedgerRunStamp</c>), only on credits; <c>null</c> for everything else and for entries from before.
    /// </summary>
    public int? PracticeSessionId { get; set; }
    public PracticeSession? PracticeSession { get; set; }

    /// <summary>The test attempt whose submission booked this entry (B-1154), like <see cref="PracticeSessionId"/>.</summary>
    public int? TestAttemptId { get; set; }
    public TestAttempt? TestAttempt { get; set; }
}
