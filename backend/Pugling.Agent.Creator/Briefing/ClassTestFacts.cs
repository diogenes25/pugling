using System.Text;

namespace Pugling.Agent.Creator.Briefing;

/// <summary>One mistake the supervisor entered from a corrected class test, as far as it shapes new content (B-4000).</summary>
/// <param name="Art">What kind of mistake it was.</param>
/// <param name="Text">The supervisor's free text.</param>
/// <param name="ExerciseTitle">The catalog exercise it was linked to, or <c>null</c>.</param>
public sealed record ClassTestMistake(KlassenarbeitFehlerArt Art, string Text, string? ExerciseTitle);

/// <summary>
/// What the school actually marked wrong in the child's last written class tests of the subject, turned into prompt rules
/// (B-4000). Like the feedback block it is bounded and stable, and it exists only when building for one child.
/// </summary>
public sealed record ClassTestFacts(IReadOnlyList<ClassTestMistake> Mistakes)
{
    /// <summary>At most this many mistakes are named - more would overload local models.</summary>
    public const int MaxMistakes = 15;

    /// <summary>How many of the latest written tests of the subject are read.</summary>
    public const int MaxTests = 3;

    /// <summary>No mistakes known.</summary>
    public static readonly ClassTestFacts None = new([]);

    /// <summary>The prompt section, or an empty string without mistakes.</summary>
    public string ToPromptText()
    {
        var spelling = Lines(KlassenarbeitFehlerArt.Spelling);
        var content = Lines(KlassenarbeitFehlerArt.Content);
        if (spelling.Count == 0 && content.Count == 0) return "";
        var text = new StringBuilder();
        text.AppendLine("## Fehler aus den letzten Klassenarbeiten dieses Kindes (als Regeln befolgen)");
        // "Other" (misread task, out of time) says nothing about the material, so it never reaches the prompt.
        if (spelling.Count > 0)
            text.AppendLine($"- Schreibfallen gezielt üben bzw. mit Bedacht einbauen, denn hier hat das Kind in der Arbeit Punkte verloren: {string.Join("; ", spelling)}");
        if (content.Count > 0)
            text.AppendLine($"- Diesen Stoff wiederholen, er war in der Arbeit falsch oder fehlte: {string.Join("; ", content)}");
        return text.ToString();
    }

    // Entered order is the database order, which is stable; duplicates (same text twice) collapse to one line.
    private List<string> Lines(KlassenarbeitFehlerArt art) =>
        [.. Mistakes.Where(m => m.Art == art && !string.IsNullOrWhiteSpace(m.Text))
            .Select(m => m.ExerciseTitle is null ? m.Text.Trim() : $"{m.Text.Trim()} (Übung „{m.ExerciseTitle}“)")
            .Distinct().Take(MaxMistakes)];
}
