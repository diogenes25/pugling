using System.Text.RegularExpressions;

namespace Pugling.Api.Services.Shared;

/// <summary>
/// Reads the stuff a homework text names (B-3100): "Unit 3" or "Kapitel 3" and "Vokabeln 1 bis 5". Rules only, no model: a
/// misread "1 bis 5" would falsify the target of the child's standing, and rules can be tested. What no rule hits yields
/// nothing - never a guess.
/// </summary>
public static partial class HomeworkStoffParser
{
    /// <summary>What the text names: a unit number and an optional inclusive word range of the unit's word list (1-based).</summary>
    public record Reading(int UnitNumber, int? WordFrom, int? WordTo);

    // The keywords a unit is called by in the books of the family (Access: Unit, Découvertes: Unité, Latin books: Lektion).
    [GeneratedRegex(@"\b(?:unit|unité|unite|kapitel|lektion|lecon|leçon)\s*(\d{1,3})\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex UnitRule();

    [GeneratedRegex(@"\b(?:vokabeln|vokabel|wörter|woerter|words|vocab|vocabulary|mots)\s*(?:nr\.?\s*)?(\d{1,4})\s*(?:bis|-|–|to|à)\s*(\d{1,4})\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex WordsRule();

    /// <summary>
    /// The reading of <paramref name="text"/>, or <c>null</c> when it names no unit. A word range counts only when it is a proper
    /// range (1 ≤ from ≤ to); an inverted or zero-based one is dropped, the unit stays.
    /// </summary>
    public static Reading? Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        var unit = UnitRule().Match(text);
        if (!unit.Success) return null;
        int? from = null, to = null;
        var words = WordsRule().Match(text);
        if (words.Success && int.Parse(words.Groups[1].Value) is var a && int.Parse(words.Groups[2].Value) is var b && a >= 1 && a <= b)
            (from, to) = (a, b);
        return new Reading(int.Parse(unit.Groups[1].Value), from, to);
    }

    /// <summary>Does a unit label as printed in the book ("Unit 3 – Growing up") carry <paramref name="number"/> after a unit keyword?</summary>
    public static bool LabelCarries(string label, int number) =>
        UnitRule().Matches(label).Any(m => int.Parse(m.Groups[1].Value) == number);
}
