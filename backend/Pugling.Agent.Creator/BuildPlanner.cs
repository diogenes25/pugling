using System.Net;
using Pugling.Client;

namespace Pugling.Agent.Creator;

/// <summary>
/// The request of the <c>build</c> verb (B-703): which target exercise gets prerequisites, and whether they are linked from
/// the unit's existing exercises (no language model) or generated.
/// </summary>
/// <param name="TargetExerciseId">The target exercise; it stays the top level (3) and carries no link itself.</param>
/// <param name="Existing"><c>--existing</c>: link existing exercises of the same unit, no model call.</param>
/// <param name="DryRun">Resolve and report only; nothing is written.</param>
public sealed record BuildRequest(int TargetExerciseId, bool Existing, bool DryRun)
{
    /// <summary>Reads the request; the target is required, everything else is optional.</summary>
    public static BuildRequest Parse(CommandLine command) =>
        new(command.RequiredInt("exercise-id"), command.Flag("existing"), command.Flag("dry-run"));
}

/// <summary>What the planner found on the target's build path before anything is written.</summary>
/// <param name="Target">The target exercise.</param>
/// <param name="Taken">Levels that already hold a prerequisite, with that exercise's id and title.</param>
/// <param name="FreeLevels">The levels (1, 2) without a prerequisite, ascending.</param>
/// <param name="Unit">Every exercise of the unit, the pool for <c>--existing</c>.</param>
public sealed record BuildGround(
    ExerciseDetail Target,
    IReadOnlyDictionary<int, (int Id, string Title)> Taken,
    IReadOnlyList<int> FreeLevels,
    IReadOnlyList<ExerciseSummary> Unit);

/// <summary>One prerequisite of a build run and what happened to it.</summary>
/// <param name="Level">The build level it fills.</param>
/// <param name="ExerciseId">The exercise, <c>null</c> when none was created or found.</param>
/// <param name="Title">Its title, or the reason none was found.</param>
/// <param name="Type">Its type key.</param>
/// <param name="Written">The link is stored (<c>false</c> in a dry run).</param>
/// <param name="Failure">Why this level failed, <c>null</c> when it did not.</param>
public sealed record BuildItem(int Level, int? ExerciseId, string Title, string Type, bool Written, string? Failure = null);

/// <summary>The result of a build run.</summary>
/// <param name="Request">The request as resolved.</param>
/// <param name="Ground">What the target's path looked like before the run.</param>
/// <param name="Items">One entry per level the run tried, ascending.</param>
public sealed record BuildOutcome(BuildRequest Request, BuildGround Ground, IReadOnlyList<BuildItem> Items)
{
    /// <summary>Exit code of a run that found no free level or no eligible exercise.</summary>
    public const int NothingNewExitCode = 3;

    /// <summary>0 = done, 1 = a level failed (the others stand), 3 = nothing free or nothing eligible.</summary>
    public int ExitCode => Items.Any(i => i.Failure is { } f && f != NoCandidate)
        ? 1
        : Items.Any(i => i.Failure is null) ? 0 : NothingNewExitCode;

    /// <summary>Marker for a level that found no eligible exercise (not a failure, the unit just has none).</summary>
    public const string NoCandidate = "keine passende Übung";

    /// <summary>The report the console prints.</summary>
    public IReadOnlyList<string> Report()
    {
        var target = Ground.Target;
        var lines = new List<string> { $"Ziel-Übung {target.Id} „{target.Title}“ ({target.Type}) in {target.SeriesUnitLabel}" };
        foreach (var (level, (id, title)) in Ground.Taken.OrderBy(t => t.Key))
            lines.Add($"  Stufe {level}: schon belegt durch #{id} {title} – bleibt");
        foreach (var item in Items)
        {
            var state = item.Failure is { } why ? $"nicht angelegt: {why}"
                : item.Written ? $"verknüpft: #{item.ExerciseId} {item.Title} ({item.Type})"
                : $"Trockenlauf: #{item.ExerciseId?.ToString() ?? "neu"} {item.Title} ({item.Type})";
            lines.Add($"  Stufe {item.Level}: {state}");
        }
        if (Ground.FreeLevels.Count == 0)
            lines.Add("Nichts frei: beide Vorstufen-Stufen sind belegt. Eine belegte Stufe wird nie ersetzt oder verdoppelt.");
        else if (Request.DryRun) lines.Add("Trockenlauf – nichts geschrieben.");
        lines.Add("Ein Mensch nimmt die Vorstufen in den Plan: Stufung an der Position einschalten (B-701). Der Agent legt nie eine Position an. "
            + "Er prüft nicht, ob eine verknüpfte Übung schon Position eines Plans ist – das ist vor dem Einschalten der Stufung zu sehen.");
        return lines;
    }
}

/// <summary>
/// The <c>build</c> verb (B-703): easier prerequisites for a target exercise, in the unit of the target.
/// <para>
/// Two ways, one rule: <b>read everything first, write after</b>, and only <b>free levels</b> are ever filled. A second run
/// therefore adds what is missing and never a second prerequisite on a taken level - the server would accept it and play
/// the one with the smallest id, so the duplicate would sit there unseen. Nothing free is exit 3.
/// </para>
/// <para>
/// <c>--existing</c> links exercises the unit already has (no language model): same unit, an exercise the creator may
/// change, easier by the type ranking <see cref="Rank"/>, not itself on a path. The model mode generates one Cloze per free
/// level through the ordinary pipeline, so C# still checks the solution (B-460) and the self-test runs. Neither creates a
/// position or a plan: modeled content becomes duty only when a human takes it into a plan (B-703 decision 1).
/// </para>
/// </summary>
public sealed class BuildPlanner(CreatorApi creator, CreatorPipeline pipeline)
{
    /// <summary>The highest prerequisite level; the target is level 3 (<c>Exercise.BuildLevelMaxPrerequisite</c>).</summary>
    public const int MaxLevel = 2;

    // Easier = lower. A statement of intent (B-703 decision 5), not a measured difficulty: the catalog has no such figure.
    // Only types whose whole content lives in the exercise config are linkable - a PUT replaces it, and a vocabulary
    // exercise keeps its words in the item table.
    private static readonly Dictionary<string, int> Linkable = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Matching"] = 1,
        ["Cloze"] = 2,
        ["Grammar"] = 3,
        ["Translation"] = 4,
        ["Essay"] = 4,
    };

    // A target may also be a vocabulary list; it is never linked as a prerequisite.
    private static readonly Dictionary<string, int> TargetOnly = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Vocabulary"] = 3,
    };

    /// <summary>The rank of a type, <c>null</c> when the ranking does not know it.</summary>
    public static int? Rank(string type) =>
        Linkable.TryGetValue(type, out var r) ? r : TargetOnly.TryGetValue(type, out var t) ? t : null;

    /// <summary>
    /// Reads the target and its unit and works out the free levels. A target that is itself a prerequisite is a usage error:
    /// the path is one level deep.
    /// </summary>
    public async Task<BuildGround> ReadAsync(int targetId, CancellationToken ct)
    {
        ExerciseDetail target;
        try
        {
            target = await creator.GetExerciseDetailAsync(targetId, ct);
        }
        catch (PuglingApiException ex) when (ex.StatusCode is HttpStatusCode.NotFound)
        {
            throw new AgentUsageException($"Übung {targetId} gibt es nicht.");
        }
        if (target.BuildTargetExerciseId is { } owner)
            throw new AgentUsageException(
                $"Übung {targetId} ist selbst eine Vorstufe von Übung {owner}; ein Aufbau-Weg ist eine Ebene tief – nenne die Ziel-Übung {owner}.");

        var unit = await creator.SearchExercisesAsync(seriesUnitId: target.SeriesUnitId, take: 500, ct: ct);
        var taken = unit.Where(e => e.BuildTargetExerciseId == targetId && e.BuildLevel is >= 1 and <= MaxLevel)
            .GroupBy(e => e.BuildLevel!.Value)
            .ToDictionary(g => g.Key, g => { var first = g.OrderBy(e => e.Id).First(); return (first.Id, first.Title); });
        var free = Enumerable.Range(1, MaxLevel).Where(l => !taken.ContainsKey(l)).ToList();
        return new BuildGround(target, taken, free, unit);
    }

    /// <summary>
    /// <c>--existing</c>: links existing exercises of the target's unit to its free levels, easiest first. The pool is
    /// read before the first write; a dry run stops there.
    /// </summary>
    public async Task<BuildOutcome> LinkExistingAsync(BuildRequest request, CancellationToken ct)
    {
        var ground = await ReadAsync(request.TargetExerciseId, ct);
        if (ground.FreeLevels.Count == 0) return new BuildOutcome(request, ground, []);
        var targetRank = Rank(ground.Target.Type)
                         ?? throw new AgentUsageException(
                             $"Der Typ {ground.Target.Type} hat in der Rangfolge keinen Platz – ohne ihn lässt sich nicht sagen, was leichter ist.");

        // A pool exercise must be easier, writable by this account, outside any path, and no target of one.
        var onPath = ground.Unit.Where(e => e.BuildTargetExerciseId is not null).Select(e => e.Id)
            .Concat(ground.Unit.Where(e => e.BuildTargetExerciseId is not null).Select(e => e.BuildTargetExerciseId!.Value))
            .ToHashSet();
        var pool = ground.Unit
            .Where(e => e.Id != ground.Target.Id && e.IsOwn && !onPath.Contains(e.Id)
                        && Linkable.TryGetValue(e.Type, out var rank) && rank < targetRank)
            .OrderBy(e => Linkable[e.Type]).ThenBy(e => e.Id)
            .Take(ground.FreeLevels.Count)
            .ToList();

        var items = new List<BuildItem>();
        for (var i = 0; i < ground.FreeLevels.Count; i++)
        {
            var level = ground.FreeLevels[i];
            if (i >= pool.Count)
            {
                items.Add(new BuildItem(level, null, BuildOutcome.NoCandidate, "", false, BuildOutcome.NoCandidate));
                continue;
            }
            var pick = pool[i];
            if (request.DryRun)
            {
                items.Add(new BuildItem(level, pick.Id, pick.Title, pick.Type, false));
                continue;
            }
            try
            {
                await LinkAsync(pick.Id, level, ground.Target.Id, ct);
                items.Add(new BuildItem(level, pick.Id, pick.Title, pick.Type, true));
            }
            catch (PuglingApiException ex)
            {
                items.Add(new BuildItem(level, null, pick.Title, pick.Type, false, $"{(int)ex.StatusCode} {ex.Code}: {ex.Message}"));
            }
        }
        return new BuildOutcome(request, ground, items);
    }

    /// <summary>
    /// The model mode: one Cloze per free level through the pipeline (briefing, rules, self-test), each linked by the POST that
    /// creates it. A level whose draft fails is named and the other level still runs; the run then exits 1.
    /// </summary>
    public async Task<BuildOutcome> GenerateAsync(BuildRequest request, GenerationRequest template, CancellationToken ct)
    {
        var ground = await ReadAsync(request.TargetExerciseId, ct);
        // The model always writes Cloze, so the target must rank above it: a Matching or Cloze target would get a prerequisite
        // that is not easier. Checked before the first model call; nothing free needs no check (the run is exit 3).
        if (ground.FreeLevels.Count > 0 && !(Rank(ground.Target.Type) is { } rank && rank > Linkable["Cloze"]))
            throw new AgentUsageException(
                $"Zu einer {ground.Target.Type}-Übung lässt sich keine leichtere Cloze-Vorstufe erzeugen – die Rangfolge kennt dort nichts Leichteres.");
        var items = new List<BuildItem>();
        foreach (var level in ground.FreeLevels)
        {
            var generation = template with
            {
                TypeKey = "Cloze",
                Topic = Topic(ground.Target, level),
                SeriesId = ground.Target.SeriesId,
                SeriesUnitId = ground.Target.SeriesUnitId,
                UnitId = ground.Target.SeriesUnitId,
                DryRun = request.DryRun,
                Build = new BuildLink(ground.Target.Id, level),
            };
            var (_, outcome) = await pipeline.CreateAsync(generation, ct);
            items.Add(outcome switch
            {
                { DraftAccepted: false } => new BuildItem(level, null, outcome.Title, "Cloze", false,
                    "Entwurf verletzt die Regeln: " + string.Join(" | ", outcome.Violations)),
                { RolledBack: true } => new BuildItem(level, null, outcome.Title, "Cloze", false,
                    $"Selbsttest nur {outcome.SelfTestPercent} % – wieder gelöscht (--strict)"),
                _ => new BuildItem(level, outcome.ExerciseId, outcome.Title, "Cloze", !request.DryRun),
            });
        }
        return new BuildOutcome(request, ground, items);
    }

    /// <summary>The task text per level: what "easier" means is said, not left to the model.</summary>
    private static string Topic(ExerciseDetail target, int level) =>
        level == 1
            ? $"Leichte Vorstufe 1 (erkennen) zu der Übung „{target.Title}“: sehr kurze Sätze, genau eine Lücke je Satz, "
              + "klar unterscheidbare Ablenker; derselbe Stoff, nur einfacher."
            : $"Leichte Vorstufe 2 (einsetzen mit Auswahl) zu der Übung „{target.Title}“: kurze Sätze, Lücken mit Wortbank, "
              + "etwas mehr als Stufe 1, aber deutlich leichter als die Ziel-Übung; derselbe Stoff.";

    /// <summary>Stores the link on an existing exercise: the PUT is a full representation, so every field is read and sent back.</summary>
    private async Task LinkAsync(int exerciseId, int level, int targetId, CancellationToken ct)
    {
        var d = await creator.GetExerciseDetailAsync(exerciseId, ct);
        var route = (await creator.GetExerciseTypesAsync(ct))
            .FirstOrDefault(m => string.Equals(m.Type, d.Type, StringComparison.OrdinalIgnoreCase))?.AuthoringRoute
            ?? throw new AgentUsageException($"Der Server kennt keinen Übungstyp '{d.Type}'.");
        var payload = new ExercisePayload<System.Text.Json.JsonElement>(d.Title, d.OrderIndex, d.RewardPoints, d.Config,
            d.SuggestedBonus, d.GradeMin, d.GradeMax, d.SchoolTypes, d.Source, d.CategoryId, d.Description,
            d.DefaultUseLeitner, d.DefaultRequireTypedTest, d.DefaultStage, d.DefaultItemCount, d.ExecutePublic,
            d.InterestTagIds, d.GrammarTopicIds, d.BookPages, level, targetId);
        await creator.UpdateExerciseAsync(d.SeriesId, d.SeriesUnitId, route, exerciseId, payload, ct);
    }
}
