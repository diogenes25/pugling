using Pugling.Agent.Creator.Briefing;
using Pugling.Client;

namespace Pugling.Agent.Creator;

/// <summary>
/// How hard the generated plan is: passing threshold, points per met goal and the coin penalty for a
/// missed obligation. German values on purpose - they are the same three words the study-plan wizard
/// offers the father, and the option is typed by a human.
/// </summary>
public enum PlanIntensity
{
    /// <summary>Gentle start: pure reward, no penalty at all.</summary>
    Locker,
    /// <summary>The product's default balance.</summary>
    Normal,
    /// <summary>High bar and a noticeable penalty.</summary>
    Intensiv,
}

/// <summary>
/// The request for a generated study plan: the same briefing as a single exercise, spanning several
/// exercise types, plus the container's own frame (run and intensity).
/// </summary>
/// <param name="Base">The shared request (child/profile/location/unit); the planner sets type and topic per part.</param>
/// <param name="Types">The exercise types the plan consists of - in this order.</param>
/// <param name="PerType">
/// <b>Exercises</b> per type, one position each. Not to be confused with the class test's option of the
/// same name, which counts tasks: a plan's tasks per exercise come from the request's own item count.
/// </param>
/// <param name="Intensity">Passing threshold, points and penalty of every position.</param>
/// <param name="StartDate">First day of the run; today if not given.</param>
/// <param name="DurationDays">Length of the run in days.</param>
/// <param name="Title">Title of the plan; formed from the unit or topic if not given.</param>
public sealed record PlanRequest(
    GenerationRequest Base,
    IReadOnlyList<string> Types,
    int PerType,
    PlanIntensity Intensity,
    DateOnly? StartDate,
    int DurationDays,
    string? Title);

/// <summary>An exercise that was created but did not make it into the plan as a position.</summary>
/// <param name="ExerciseId">The exercise; it stays in the catalog and can be assigned by hand.</param>
/// <param name="Error">Why the server refused the position.</param>
public sealed record FailedPosition(int ExerciseId, string Error);

/// <summary>The result of a plan-generation run.</summary>
/// <param name="Title">The title used.</param>
/// <param name="Parts">All parts in request order.</param>
/// <param name="ExerciseIds">The exercises actually created.</param>
/// <param name="PlanId">The created study plan (only without a dry run and with at least one position).</param>
/// <param name="PositionIds">The positions created in that plan, in plan order.</param>
/// <param name="FailedPositions">Created exercises the plan refused; empty in the normal case.</param>
/// <param name="WordLists">
/// The unit's book word lists assigned instead of generated vocabulary exercises (B-463); empty without a book list.
/// </param>
public sealed record PlanOutcome(
    string Title,
    IReadOnlyList<GeneratedPart> Parts,
    IReadOnlyList<int> ExerciseIds,
    int? PlanId,
    IReadOnlyList<int> PositionIds,
    IReadOnlyList<FailedPosition> FailedPositions,
    IReadOnlyList<UnitWordList> WordLists)
{
    /// <summary>
    /// Did every part come out clean <b>and</b> reach the plan?
    /// <para>
    /// The self-test share is part of the question, and that is not pedantry: without <c>--strict</c> an
    /// exercise whose own solutions only match 60 % is <i>not</i> withdrawn, and here it would become a
    /// <b>daily obligation with a coin penalty</b>. Reporting that as a finished plan would be worse than
    /// what <c>create</c> does for the very same exercise - there it is already an error.
    /// </para>
    /// <para>
    /// This is <see cref="Drafting.GenerationOutcome.Published"/> plus one exemption: a dry run produces no
    /// exercise id and no self-test, and must still count as complete. Hence the condition is spelled out
    /// rather than delegated.
    /// </para>
    /// </summary>
    public bool Complete =>
        FailedPositions.Count == 0
        && Parts.All(p => p.Outcome is { DraftAccepted: true, RolledBack: false } outcome
                          && (outcome.ExerciseId is null || outcome.SelfTestPercent == 100));
}

/// <summary>What one intensity means for every position of the plan.</summary>
/// <param name="Pass">Passing threshold of the position test, in percent.</param>
/// <param name="Points">Points booked when the daily goal is met.</param>
/// <param name="Penalty">Coins withdrawn for a missed obligation - the product's "stick"; 0 = pure reward.</param>
public readonly record struct PlanSettings(int Pass, int Points, int Penalty);

/// <summary>
/// Plans a <b>playable study plan</b>: several exercises on the same material, each becoming a position
/// with its own daily goal, points and penalty. The counterpart to <see cref="ExamPlanner"/> - same flow,
/// different container: a study plan with positions instead of a class test.
/// <para>
/// Two properties are the whole reason this is wired in C# rather than left to the model. A failed type
/// costs the plan one position, not all of them, so a half-successful run stays <i>visibly</i>
/// half-successful. And the plan is created <b>inactive</b>: machine-written content must not become an
/// obligation - and therefore a source of penalty coins - before a human has looked at it.
/// </para>
/// </summary>
public sealed class PlanPlanner(CreatorPipeline pipeline, SupervisorApi supervisor)
{
    /// <summary>
    /// Passing threshold, points per met goal and coin penalty per intensity.
    /// <para>
    /// <b>Deliberately the same figures as the study-plan wizard's <c>INTENSITY</c></b>
    /// (<c>frontend/src/vater/VaterWizard.tsx</c>): one rule, two languages. The console cannot import the
    /// TypeScript constant, so it is ported rather than shared - a second, diverging heuristic for the same
    /// question would be a second place to forget when the balance changes.
    /// </para>
    /// </summary>
    /// <remarks>
    /// Public so that the console can <b>report</b> the figures it is about to apply without holding a
    /// second copy of them - that copy is exactly what the note above rules out.
    /// </remarks>
    public static IReadOnlyDictionary<PlanIntensity, PlanSettings> Intensities { get; } =
        new Dictionary<PlanIntensity, PlanSettings>
        {
            [PlanIntensity.Locker] = new(70, 10, 0),
            [PlanIntensity.Normal] = new(80, 20, 5),
            [PlanIntensity.Intensiv] = new(90, 30, 10),
        };

    /// <summary>Generates the exercises and, from them, the study plan with one position each.</summary>
    public async Task<PlanOutcome> RunAsync(PlanRequest request, CancellationToken ct = default)
    {
        // All five checks come before the first model call: a run that cannot end in a plan should not
        // cost minutes of generation first.
        if (request.Types.Count == 0)
            throw new AgentUsageException("Ein Lehrplan braucht mindestens einen Übungstyp (--types).");
        pipeline.EnsureSupported(request.Types);
        if (request.PerType <= 0)
            throw new AgentUsageException($"--per-type erwartet mindestens 1, bekam {request.PerType}.");
        // The run is not left to the server: it silently turns a non-positive value into 10 days, while
        // help and README promise 14 - a typo would produce a plan whose length nobody stated.
        if (request.DurationDays <= 0)
            throw new AgentUsageException($"--days erwartet mindestens 1, bekam {request.DurationDays}.");
        if (request.Base.ChildId is null)
            throw new AgentUsageException(
                "Ein Lehrplan gehört immer einem Kind – gib --child <id> an. "
                + "(--profile allein genügt nur für den gemeinsamen Katalog, also bei 'create' und 'exam'.)");

        // Briefed once before the parts, title given or not: a wrong series, unit, child, profile or interest is a
        // usage error of the whole request (exit 2), not a failed part (B-308).
        // A sentence-card test drafts one sentence per weak word without a card (B-1421); that selection ignores the part,
        // so every part of a multi-part run would get the same sentences, or all would fail alike. Only `create` builds it.
        if (request.Base.SchoolTest && request.Base.UseWeakWords)
            throw new AgentUsageException("--schultest mit --use-weak entwirft Satzkarten aus den schwachen Wörtern und gilt nur für create.");
        var briefing = await pipeline.BriefAsync(request.Base, ct);
        var derived = DeriveTitle(request, briefing);
        var title = request.Title?.Trim() is { Length: > 0 } given ? given : derived;
        var parts = new List<GeneratedPart>();
        var grammarPart = 0;
        // The plan's positions in type order: a book word list where the unit has one, otherwise what was generated.
        var assigned = new List<(int ExerciseId, UnitWordList? WordList)>();
        var wordLists = new List<UnitWordList>();

        foreach (var typeKey in request.Types)
        {
            // The book's lists already hold every pair the agent would copy into a slice - whole, and in the book's
            // direction. Assigning them covers the unit's vocabulary instead of a sixth of it, and leaves no ten-word
            // duplicates in the catalog (B-463). --per-type therefore does not apply here.
            if (IsVocabulary(typeKey) && briefing.UnitWordLists.Count > 0)
            {
                // Named twice, the type still means the one word list - a second round would duplicate every position.
                if (wordLists.Count == 0)
                {
                    wordLists.AddRange(briefing.UnitWordLists);
                    assigned.AddRange(briefing.UnitWordLists.Select(l => (l.ExerciseId, (UnitWordList?)l)));
                }
                continue;
            }

            for (var n = 1; n <= request.PerType; n++)
            {
                var part = request.Base with
                {
                    TypeKey = typeKey,
                    // One --count for every type, held to each type's bounds (B-596: a vocabulary part takes 5 to 10 words).
                    ItemCount = Drafting.DraftRules.ClampCount(typeKey, request.Base.ItemCount),
                    Topic = PartTopic(request.Base.Topic ?? title, typeKey, n, request.PerType, briefing.GrammarTopicLabels,
                        GrammarTypes.Contains(typeKey) ? grammarPart++ : -1),
                    // Each exercise of a type takes the next slice of the unit's word list, so two vocabulary
                    // exercises practice twenty words instead of the same ten twice.
                    Part = n - 1,
                };

                try
                {
                    var (_, outcome) = await pipeline.CreateAsync(part, ct);
                    parts.Add(new GeneratedPart(typeKey, outcome, null));
                    if (outcome is { RolledBack: false, ExerciseId: int created }) assigned.Add((created, null));
                }
                catch (Exception ex) when (ex is AgentException or AgentUsageException or PuglingApiException)
                {
                    // A failed exercise costs the plan one position, not all of them: the others keep running.
                    parts.Add(new GeneratedPart(typeKey, null, ex.Message));
                }
            }
        }

        var exerciseIds = parts
            .Select(p => p.Outcome)
            .Where(o => o is { RolledBack: false })
            .Select(o => o!.ExerciseId)
            .OfType<int>()
            .ToList();

        // A plan without a single position would be an empty container the father has to clean up.
        if (request.Base.DryRun || assigned.Count == 0)
            return new PlanOutcome(title, parts, exerciseIds, null, [], [], wordLists);

        var plan = await supervisor.CreatePlanAsync(new CreatePlanDto(
            ChildId: request.Base.ChildId.Value,
            Title: title,
            // The plan carries the subject and unit the exercises were generated for (B-539): the subject groups the
            // activation rule, so switching the plan on later only replaces the child's plan of that subject.
            SubjectId: request.Base.SubjectId,
            SeriesUnitId: request.Base.SeriesUnitId,
            StartDate: request.StartDate,
            DurationDays: request.DurationDays,
            Description: $"Vom KI-Creator erzeugt ({string.Join(", ", request.Types)}, Intensität {request.Intensity}). "
                         + "Bitte prüfen und dann aktivieren.",
            // The run must not take over the child's evening: an unreviewed plan stays off until a human
            // switches it on. Created active, it would additionally deactivate the plan of its subject played today.
            Active: false), ct);

        var settings = Intensities[request.Intensity];
        var positionIds = new List<int>();
        var failedPositions = new List<FailedPosition>();
        foreach (var (exerciseId, wordList) in assigned)
        {
            try
            {
                var position = await supervisor.AddPositionAsync(plan.Id, wordList is not null
                    ? BookListPosition(wordList, request.DurationDays, settings)
                    : new CreatePositionDto(
                        ExerciseId: exerciseId,
                        Order: null,
                        // No stage: the number is the vocabulary scale, and every other type reads it differently.
                        // Left out, the server resolves the exercise's own default instead of a misread figure.
                        Stage: null,
                        ItemCount: null,
                        Scope: null,
                        Cadence: GoalCadence.Daily,
                        OrderStrategy: null,
                        GoalThreshold: settings.Pass,
                        RequireTypedTest: null,
                        UseLeitner: null,
                        MaxBox: null,
                        BoxIntervalDays: null,
                        StageSchedule: null,
                        PointsGoalMet: settings.Points,
                        PenaltyCoins: settings.Penalty,
                        // Everything below stays empty on purpose: those fields inherit the exercise's own bonus
                        // suggestion (the hybrid principle), and the agent knows nothing better about them.
                        NewContentPoints: null,
                        ComboThreshold: null,
                        ComboBonusPoints: null,
                        SpeedThresholdSeconds: null,
                        SpeedBonusPoints: null), ct);
                positionIds.Add(position.Id);
            }
            catch (PuglingApiException ex)
            {
                // The same rule as in the generation loop, and here the more important half of it: the plan
                // already exists at this point. Letting the exception out would leave the father with a
                // half-filled plan whose id he never got to see.
                failedPositions.Add(new FailedPosition(exerciseId, ex.Message));
            }
        }

        return new PlanOutcome(title, parts, exerciseIds, plan.Id, positionIds, failedPositions, wordLists);
    }

    /// <summary>The free-text stage of the vocabulary scale (<c>TestStage.FreeText</c> on the server).</summary>
    private const int FreeTextStage = 4;

    /// <summary>
    /// The position of a book word list: everything a long list needs to be learnable within the run (B-463).
    /// <para>
    /// The Leitner box with a daily dose is how a single obligation carries a big list over weeks (B-04); the dose is
    /// sized so that the last new word comes on the last day, the only deadline the run knows. The test is typed on
    /// the free-text stage, because the class test it prepares is written - new words are shown for acquaintance
    /// first anyway (B-419). Points and penalty follow the intensity like every other position.
    /// </para>
    /// <para>
    /// <c>AllowShortList</c>: the book's list is the unit's whole list, so a short one is the book's choice, not an unfinished
    /// exercise - B-596 decision 5 assigns it anyway (B-1450).
    /// </para>
    /// </summary>
    public static CreatePositionDto BookListPosition(UnitWordList list, int durationDays, PlanSettings settings) =>
        new(ExerciseId: list.ExerciseId,
            Order: null,
            Stage: FreeTextStage,
            ItemCount: null,
            Scope: null,
            Cadence: GoalCadence.Daily,
            OrderStrategy: null,
            GoalThreshold: settings.Pass,
            RequireTypedTest: true,
            UseLeitner: true,
            MaxBox: null,
            BoxIntervalDays: null,
            StageSchedule: null,
            PointsGoalMet: settings.Points,
            PenaltyCoins: settings.Penalty,
            NewContentPoints: null,
            ComboThreshold: null,
            ComboBonusPoints: null,
            SpeedThresholdSeconds: null,
            SpeedBonusPoints: null,
            TimeSlots: null,
            NewItemsPerDay: Math.Max(1, (list.ItemCount + durationDays - 1) / durationDays),
            AllowShortList: true);

    private static bool IsVocabulary(string typeKey) =>
        string.Equals(typeKey, "Vocabulary", StringComparison.OrdinalIgnoreCase);

    /// <summary>The types whose exercises practice a grammar point rather than words - each gets one of the unit's topics.</summary>
    private static readonly HashSet<string> GrammarTypes = new(["Cloze", "Grammar"], StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// The topic of one part. A grammar-practicing part names one of the unit's grammar topics, in turn: with
    /// "question tags" and "past progressive" in the unit, two cloze texts become one on each instead of two
    /// texts that mix everything. The rest keeps the part number, so that several exercises of the same type do
    /// not come back as the same exercise n times.
    /// </summary>
    public static string PartTopic(string subject, string typeKey, int n, int perType,
        IReadOnlyList<string> grammarTopics, int grammarPart) =>
        grammarPart >= 0 && grammarTopics.Count > 0
            ? $"{subject} – Schwerpunkt: {grammarTopics[grammarPart % grammarTopics.Count]}"
              // Fewer topics than parts: the second round on a topic must still read differently from the first.
              + (grammarPart >= grammarTopics.Count ? $" (Teil {grammarPart / grammarTopics.Count + 1})" : "")
            : $"{subject} (Lehrplan, {typeKey} {n}/{perType})";

    /// <summary>
    /// The title from the material: the request's unit, otherwise the topic. Taken from the briefing
    /// rather than guessed - the unit label should be the one the exercises name as their source.
    /// </summary>
    private static string DeriveTitle(PlanRequest request, Briefing.CreatorBriefing briefing) =>
        $"Lehrplan: {briefing.Material.Unit.Label}";
}
