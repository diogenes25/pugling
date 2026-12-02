using Pugling.Agent.Creator.Briefing;
using Pugling.Agent.Creator.Drafting;

namespace Pugling.Agent.Creator;

/// <summary>
/// The agent's flow in one sentence: first understand the child, then let the matching exercise type do
/// its work. The order is deliberately wired here and not left to the language model - the model delivers
/// content, control stays deterministic and thus verifiable.
/// </summary>
public sealed class CreatorPipeline(BriefingBuilder briefings, IEnumerable<IExerciseStrategy> strategies)
{
    private readonly IReadOnlyList<IExerciseStrategy> _strategies = [.. strategies];

    /// <summary>The exercise types the agent can generate.</summary>
    public IReadOnlyList<string> SupportedTypes => [.. _strategies.Select(s => s.TypeKey)];

    /// <summary>
    /// Rejects every requested type the agent cannot generate as a usage error (B-313). <c>plan</c> and <c>exam</c> call it before
    /// their first model call, so a typo in <c>--types</c> ends the run with exit 2 instead of a partial plan or exam.
    /// </summary>
    public void EnsureSupported(IEnumerable<string> typeKeys)
    {
        foreach (var typeKey in typeKeys)
            if (!_strategies.Any(s => string.Equals(s.TypeKey, typeKey, StringComparison.OrdinalIgnoreCase)))
                throw UnsupportedType(typeKey);
    }

    private AgentUsageException UnsupportedType(string typeKey) =>
        new($"Übungstyp '{typeKey}' wird vom Agenten (noch) nicht erzeugt. Möglich sind: {string.Join(", ", SupportedTypes)}.");

    /// <summary>Build only the briefing (verb <c>briefing</c>) - without a language model, without write access.</summary>
    public Task<CreatorBriefing> BriefAsync(GenerationRequest request, CancellationToken ct = default) =>
        briefings.BuildAsync(request, ct);

    /// <summary>Build the briefing and generate the exercise.</summary>
    public async Task<(CreatorBriefing Briefing, GenerationOutcome Outcome)> CreateAsync(
        GenerationRequest request, CancellationToken ct = default)
    {
        var strategy = _strategies.FirstOrDefault(s =>
                           string.Equals(s.TypeKey, request.TypeKey, StringComparison.OrdinalIgnoreCase))
                       ?? throw UnsupportedType(request.TypeKey);

        // Before the briefing and the model: the server refuses a vocabulary exercise above ten words (B-596), so a larger
        // --count could only end in a 400 after a model run, and fewer than five in a repair round that cannot succeed.
        var (min, max) = DraftRules.CountBounds(request.TypeKey);
        if (request.ItemCount > max)
            throw new AgentUsageException(
                $"--count {request.ItemCount} liegt über dem Maximum von {max} Aufgaben für {request.TypeKey}.");
        if (request.TypeKey.Equals(DraftRules.VocabularyTypeKey, StringComparison.OrdinalIgnoreCase) && request.ItemCount < min)
            throw new AgentUsageException(
                $"--count {request.ItemCount} liegt unter dem Minimum von {min} Wörtern für eine Vokabelübung.");
        var briefing = await briefings.BuildAsync(request, ct);
        if (request.SchoolTest && request.UseWeakWords)
            request = request with { ItemCount = SentenceCardCount(briefing, request.ItemCount) };
        var outcome = await strategy.RunAsync(briefing, request, ct);
        return (briefing, outcome);
    }

    // A sentence-card test has one sentence per weak word without a card (B-1421): its slice holds exactly those, and a
    // test shorter than the rules allow is nothing to do rather than a draft the model cannot get right.
    private static int SentenceCardCount(CreatorBriefing briefing, int requested)
    {
        if (briefing.WordPairs.Count >= DraftRules.MinItems) return briefing.WordPairs.Count;
        // Name the actual limit: a --count below the minimum is the caller's choice, not a lack of weak words.
        if (requested < DraftRules.MinItems && briefing.WordPairs.Count == requested
            && briefing.WeakWords.Count >= DraftRules.MinItems)
            throw new AgentUsageException(
                $"--count {requested} liegt unter dem Minimum von {DraftRules.MinItems} Sätzen für einen Schultest.");
        throw new AgentNothingToDoException(
            $"Für einen Schultest aus schwachen Wörtern bleiben in der Wortliste von {briefing.SeriesUnitLabel} nur "
            + $"{briefing.WordPairs.Count} schwach beherrschte Wörter ohne Satzkarte (mindestens {DraftRules.MinItems}) – "
            + "nichts zu entwerfen.");
    }
}
