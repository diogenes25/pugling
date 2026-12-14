using System.Globalization;
using System.Text.RegularExpressions;

namespace Pugling.Agent.Creator.Drafting;

/// <summary>
/// The one form <see cref="ArithmeticStrategy"/> can compute (B-1552): the vertex form <c>f(x) = a(x − d)² + e</c> and four
/// question kinds about it. C# owns the task text and the result; the model only picks numbers and writes the worked solution
/// (B-460: what has exactly one right answer is decided here, never taken from the model).
/// </summary>
public static partial class VertexForm
{
    /// <summary>The x-coordinate of the vertex (<c>d</c>).</summary>
    public const string VertexX = "VertexX";

    /// <summary>The y-coordinate of the vertex (<c>e</c>).</summary>
    public const string VertexY = "VertexY";

    /// <summary>The value <c>f(x)</c> at a given point.</summary>
    public const string ValueAt = "ValueAt";

    /// <summary>The larger root; exists only when <c>−e/a</c> is a positive perfect square.</summary>
    public const string Root = "Root";

    /// <summary>The question kinds in the order the prompt lists them.</summary>
    public static readonly IReadOnlyList<string> Kinds = [VertexX, VertexY, ValueAt, Root];

    /// <summary>Largest magnitude of a coefficient: keeps the numbers a child can calculate by hand.</summary>
    public const decimal MaxMagnitude = 100m;

    /// <summary>
    /// Why the numbers cannot form a task of this kind, or <c>null</c> when they can. Nothing here is a heuristic: each reason
    /// is a case in which no single exact answer exists or the numbers are no school numbers.
    /// </summary>
    public static string? Problem(string? kind, decimal a, decimal d, decimal e, decimal? x)
    {
        if (!Kinds.Contains(kind ?? "", StringComparer.Ordinal))
            return $"Die Frageart '{kind}' gibt es nicht (erlaubt: {string.Join(", ", Kinds)}).";
        if (a == 0) return "a darf nicht 0 sein (sonst ist es keine quadratische Funktion).";
        foreach (var (name, value) in new[] { ("a", a), ("d", d), ("e", e), ("x", x ?? 0m) })
        {
            if (Math.Abs(value) > MaxMagnitude) return $"{name} = {value} ist zu groß (höchstens {MaxMagnitude} im Betrag).";
            if (decimal.Round(value, 2) != value) return $"{name} = {value} hat mehr als zwei Nachkommastellen.";
        }
        if (kind == ValueAt && x is null) return "Die Frageart ValueAt braucht x.";
        if (kind == Root && RootOffset(a, e) is null or 0m)
            return $"Für a = {a}, e = {e} gibt es keine zwei glatten Nullstellen (−e/a muss eine positive Quadratzahl sein).";
        return null;
    }

    /// <summary>The exact result, <c>null</c> when <see cref="Problem"/> would refuse the numbers.</summary>
    public static decimal? Answer(string? kind, decimal a, decimal d, decimal e, decimal? x) =>
        Problem(kind, a, d, e, x) is not null ? null : kind switch
        {
            VertexX => d,
            VertexY => e,
            ValueAt => a * (x!.Value - d) * (x.Value - d) + e,
            _ => d + RootOffset(a, e)!.Value,
        };

    /// <summary>The German task text; the same numbers always give the same words.</summary>
    public static string Prompt(string kind, decimal a, decimal d, decimal e, decimal? x)
    {
        var f = $"f(x) = {Expression(a, d, e)}";
        return kind switch
        {
            VertexX => $"Gegeben ist {f}. Wie lautet die x-Koordinate des Scheitelpunkts?",
            VertexY => $"Gegeben ist {f}. Wie lautet die y-Koordinate des Scheitelpunkts?",
            ValueAt => $"Gegeben ist {f}. Berechne f({Number(x!.Value)}).",
            _ => $"Gegeben ist {f}. Wie lautet die größere Nullstelle?",
        };
    }

    /// <summary>The last number of the last line of <paramref name="steps"/> - by contract that line is the result.</summary>
    public static decimal? LastNumber(string? steps)
    {
        var line = (steps ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).LastOrDefault();
        if (line is null) return null;
        // Models write the minus as U+2212, en dash, hyphen variants: all mean "negative", and reading one as "+" would accept a wrong sign.
        var normalized = line.Replace('−', '-').Replace('–', '-').Replace('—', '-').Replace('‐', '-').Replace('‑', '-').Replace(',', '.');
        var matches = NumberPattern().Matches(normalized);
        return matches.Count > 0 && decimal.TryParse(matches[^1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
            ? value
            : null;
    }

    /// <summary>The distance of both roots from <c>d</c>, <c>null</c> when they are not exact; 0 for a double root.</summary>
    private static decimal? RootOffset(decimal a, decimal e)
    {
        var square = -e / a;
        if (square < 0) return null;
        var root = decimal.Round((decimal)Math.Sqrt((double)square), 4);
        return root * root == square ? root : null;
    }

    private static string Expression(decimal a, decimal d, decimal e)
    {
        var coefficient = Math.Abs(a) == 1 ? "" : Number(Math.Abs(a));
        var square = d == 0 ? "x²" : $"(x {(d > 0 ? "−" : "+")} {Number(Math.Abs(d))})²";
        var tail = e == 0 ? "" : $" {(e > 0 ? "+" : "−")} {Number(Math.Abs(e))}";
        return $"{(a < 0 ? "−" : "")}{coefficient}{square}{tail}";
    }

    private static string Number(decimal value) =>
        value.ToString("0.##", CultureInfo.GetCultureInfo("de-DE")).Replace("-", "−");

    [GeneratedRegex(@"-?\d+(\.\d+)?")]
    private static partial Regex NumberPattern();
}
