using Pugling.Agent.Creator.Drafting;
using Pugling.Client;

namespace Pugling.Agent.Creator;

/// <summary>What a support run (<c>create --mode weakness</c>) did.</summary>
/// <param name="TagName">The child-scoped tag that marks the day's support exercise.</param>
/// <param name="WeakWords">The child's weak words the run worked from; empty means there was nothing to support.</param>
/// <param name="Outcome">The generation, when the model was asked; <c>null</c> when nothing was due.</param>
/// <param name="AlreadyToday">The exercises already under today's tag - non-empty means the run stopped before the model.</param>
/// <param name="CardedWeakWords">
/// Weak words a school test left out because each has a sentence card already; with <paramref name="WeakWords"/> empty it tells
/// "every weak word is carded" from "no weak words".
/// </param>
public sealed record WeaknessOutcome(
    string TagName,
    IReadOnlyList<WordMasteryResponse> WeakWords,
    GenerationOutcome? Outcome,
    IReadOnlyList<int> AlreadyToday,
    int CardedWeakWords = 0);

/// <summary>
/// The nightly support run (B-739): one exercise from the words a child is weak in, filed in the catalog and marked with a
/// child-scoped tag per day - never a position, never a plan. Model-made content becomes duty only when a human takes it into
/// a plan (<c>assign --tag</c>, the position form), so this run has no write access to anything the child owes (B-681
/// decisions 7 and 10). The tag is both the father's handle and the idempotency key: one support exercise per child and day.
/// </summary>
public sealed class WeaknessRun(CreatorPipeline pipeline, CreatorApi creator)
{
    /// <summary>At most this many weak words go into the exercise - the same cap the briefing puts on the prompt.</summary>
    private const int MaxWords = 15;

    /// <summary>The tag of one day's support exercises; the date makes it unique per child and day.</summary>
    public static string TagName(DateOnly day) => $"Förderung {day:yyyy-MM-dd}";

    /// <summary>
    /// Builds the day's support exercise from <paramref name="request"/> (which names the child and the place). Without weak
    /// words, or with an exercise already under today's tag, it stops before the model and writes nothing. Without
    /// <paramref name="countGiven"/> the exercise has one task per weak word, within the type's bounds (<see cref="DraftRules.CountBounds"/>).
    /// </summary>
    public async Task<WeaknessOutcome> RunAsync(GenerationRequest request, DateOnly today, bool countGiven, CancellationToken ct)
    {
        var childId = request.ChildId
                      ?? throw new AgentUsageException("Ein Förderlauf braucht ein Kind (ChildId fehlt in der Anfrage).");
        // An unattended run must not leave an exercise behind that contradicts its own solutions: below 100 % it is taken back.
        var weak = request with { UseWeakWords = true, Strict = true };
        var tagName = TagName(today);

        // The briefing reads the weak words of the exercise's language pair - the same list the draft must then cover.
        var briefing = await pipeline.BriefAsync(weak, ct);
        if (briefing.WeakWords.Count == 0) return new WeaknessOutcome(tagName, [], null, [], briefing.CardedWeakWords);

        var tag = (await creator.ListTagsAsync(childId, ct))
            .FirstOrDefault(t => string.Equals(t.Name, tagName, StringComparison.OrdinalIgnoreCase));
        if (tag is not null)
        {
            var existing = await creator.ListTagExercisesAsync(tag.Id, ct: ct);
            if (existing.Items.Count > 0)
                return new WeaknessOutcome(tagName, briefing.WeakWords, null, [.. existing.Items.Select(e => e.Id)]);
        }

        if (!countGiven) weak = weak with
        {
            ItemCount = Math.Clamp(briefing.WeakWords.Count, DraftRules.CountBounds(weak.TypeKey).Min,
            Math.Min(MaxWords, DraftRules.CountBounds(weak.TypeKey).Max))
        };
        var (_, outcome) = await pipeline.CreateAsync(weak, ct);

        // Tagged only after the exercise stands: a failed or rolled-back draft leaves no empty marker behind, so the next run
        // of the same day tries again.
        if (!weak.DryRun && outcome is { DraftAccepted: true, RolledBack: false, ExerciseId: int exerciseId })
        {
            tag ??= await creator.CreateTagAsync(new CreateTagDto(childId, tagName, null), ct);
            await creator.TagExercisesAsync(tag.Id, new TagExercisesDto([exerciseId]), ct);
        }
        return new WeaknessOutcome(tagName, briefing.WeakWords, outcome, []);
    }
}
