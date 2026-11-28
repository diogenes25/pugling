using System.Text;

namespace Pugling.Agent.Creator.Briefing;

/// <summary>One reported card (or whole exercise) of the target unit, as far as it shapes new content (B-630).</summary>
/// <param name="Reason">What was reported.</param>
/// <param name="ExerciseTitle">The reported exercise.</param>
/// <param name="Card">The card as text ("hello = hallo", or only the prompt), or <c>null</c> for the whole exercise.</param>
/// <param name="Count">How often it was reported, open and done alike.</param>
public sealed record FeedbackNote(FeedbackReason Reason, string ExerciseTitle, string? Card, int Count);

/// <summary>
/// What children reported about the target unit's exercises, turned into prompt rules (B-630, B-623 decisions 2 and 3).
/// Done reports count like open ones: they are experience, not open work. The notes are already filtered by reach - a
/// reason that lies with a child only reaches content made for that child.
/// </summary>
public sealed record FeedbackFacts(IReadOnlyList<FeedbackNote> Notes)
{
    /// <summary>
    /// At most this many reported cards are named - like the weak words, more would overload local models. The rules
    /// themselves are one line per reason and never cut.
    /// </summary>
    public const int MaxNotes = 15;

    /// <summary>No feedback at all.</summary>
    public static readonly FeedbackFacts None = new([]);

    /// <summary>The prompt section, or an empty string without feedback.</summary>
    public string ToPromptText()
    {
        if (Notes.Count == 0) return "";
        var text = new StringBuilder();
        text.AppendLine("## Rückmeldungen der Kinder zu dieser Unit (als Regeln befolgen)");

        // The difficulty is one direction, not two rules that cancel each other out.
        var harder = Total(FeedbackReason.TooEasy) - Total(FeedbackReason.TooHard);
        if (harder < 0) text.AppendLine("- Mache die Aufgaben etwas leichter als die bisherigen (als zu schwer gemeldet).");
        if (harder > 0) text.AppendLine("- Mache die Aufgaben etwas anspruchsvoller als die bisherigen (als zu leicht gemeldet).");

        Rule(text, FeedbackReason.AheadOfClass,
            "Nicht über den Stoff hinaus: keine Wörter und keine Grammatik, die im Unterricht noch nicht dran waren. Als zu früh gemeldet");
        Rule(text, FeedbackReason.TooMuchAsked,
            "Die Antwort ist nur die Vokabel bzw. die gefragte Form – keine Sätze, keine Zusatzangaben. Als zu viel verlangt gemeldet");
        Rule(text, FeedbackReason.TooStrict,
            "Wähle Antworten mit wenig Akzent- und Buchstabenfallen. Als zu streng bewertet gemeldet");
        Rule(text, FeedbackReason.WrongTranslation,
            "Diese Übersetzungen wurden als falsch gemeldet – nicht wiederverwenden");
        Rule(text, FeedbackReason.SeveralMeanings,
            "Ein Wort mit mehreren Bedeutungen nur mit eindeutigem Kontext oder mit Angabe der gemeinten Bedeutung. Gemeldet");
        Rule(text, FeedbackReason.Liked, "Gut angekommen – diesen Stil beibehalten");
        return text.ToString();
    }

    private int Total(FeedbackReason reason) => Notes.Where(n => n.Reason == reason).Sum(n => n.Count);

    // One line per reason with the reported cards it names; a reason without a card (whole-exercise reports) names the
    // exercise instead.
    private void Rule(StringBuilder text, FeedbackReason reason, string rule)
    {
        var named = Named().Where(n => n.Reason == reason).ToList();
        if (Notes.All(n => n.Reason != reason)) return;
        var examples = named.Select(n => n.Card ?? $"Übung „{n.ExerciseTitle}“").Distinct().ToList();
        text.AppendLine(examples.Count > 0 ? $"- {rule}: {string.Join("; ", examples)}" : $"- {rule}.");
    }

    // The most reported cards first, cut at MaxNotes; ties by exercise and card, so the prompt stays stable between runs.
    // One card comes as several notes (several children, a report after a done one), so they are summed before the cut.
    private IEnumerable<FeedbackNote> Named() =>
        Notes.GroupBy(n => (n.Reason, n.ExerciseTitle, n.Card))
            .Select(g => new FeedbackNote(g.Key.Reason, g.Key.ExerciseTitle, g.Key.Card, g.Sum(n => n.Count)))
            .OrderByDescending(n => n.Count).ThenBy(n => n.ExerciseTitle, StringComparer.Ordinal)
            .ThenBy(n => n.Card, StringComparer.Ordinal).Take(MaxNotes);
}
