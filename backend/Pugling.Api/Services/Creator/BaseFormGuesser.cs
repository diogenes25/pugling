namespace Pugling.Api.Services.Creator;

/// <summary>
/// B-648 decision 10: candidate base forms for an inflected surface ("is" → "be", "walked" → "walk"). A small list of
/// irregular forms per language (en, fr) plus a few English ending rules; Latin gets none on purpose. The candidates are
/// only guesses - the decoder suggests one only when it already stands in the store, and the creator confirms it.
/// </summary>
public static class BaseFormGuesser
{
    private static Dictionary<string, string> Irregular(params (string Base, string Forms)[] rows) =>
        rows.SelectMany(r => r.Forms.Split(' ').Select(f => (Form: f, r.Base)))
            .ToDictionary(x => x.Form, x => x.Base, StringComparer.Ordinal);

    private static readonly Dictionary<string, Dictionary<string, string>> IrregularForms = new(StringComparer.Ordinal)
    {
        ["en"] = Irregular(
            ("be", "am is are was were been being"), ("have", "has had having"), ("do", "does did done"),
            ("go", "goes went gone"), ("see", "saw seen"), ("come", "came"), ("take", "took taken"), ("make", "made"),
            ("get", "got gotten"), ("say", "said"), ("know", "knew known"), ("think", "thought"), ("give", "gave given"),
            ("find", "found"), ("tell", "told"), ("feel", "felt"), ("leave", "left"), ("bring", "brought"),
            ("begin", "began begun"), ("keep", "kept"), ("hold", "held"), ("write", "wrote written"), ("stand", "stood"),
            ("hear", "heard"), ("mean", "meant"), ("meet", "met"), ("run", "ran"), ("pay", "paid"), ("sit", "sat"),
            ("speak", "spoke spoken"), ("eat", "ate eaten"), ("drink", "drank drunk"), ("swim", "swam swum"),
            ("buy", "bought"), ("catch", "caught"), ("teach", "taught"), ("sing", "sang sung"), ("sleep", "slept"),
            ("win", "won"), ("lose", "lost"), ("wear", "wore worn"), ("fly", "flew flown"), ("drive", "drove driven"),
            ("ride", "rode ridden"), ("fall", "fell fallen"), ("choose", "chose chosen"), ("forget", "forgot forgotten"),
            ("break", "broke broken"), ("send", "sent"), ("build", "built"), ("understand", "understood")),
        ["fr"] = Irregular(
            ("être", "suis es est sommes êtes sont étais était étions étiez étaient été"),
            ("avoir", "ai as a avons avez ont avais avait avions aviez avaient eu"),
            ("aller", "vais vas va allons allez vont allé allée"), ("faire", "fais fait faisons faites font"),
            ("pouvoir", "peux peut pouvons pouvez peuvent pu"), ("vouloir", "veux veut voulons voulez veulent voulu"),
            ("devoir", "dois doit devons devez doivent dû"), ("savoir", "sais sait savons savez savent su"),
            ("venir", "viens vient venons venez viennent venu"), ("prendre", "prends prend prenons prenez prennent pris"),
            ("dire", "dis dit disons dites disent"), ("voir", "vois voit voyons voyez voient vu"),
            ("mettre", "mets met mettons mettez mettent mis")),
    };

    /// <summary>
    /// Candidate base forms of <paramref name="surface"/> (lower-cased) in <paramref name="language"/>, most likely
    /// first; empty when no rule applies. The surface itself is never a candidate.
    /// </summary>
    public static IReadOnlyList<string> Candidates(string surface, string language)
    {
        var s = surface.ToLowerInvariant();
        var lang = language.Split('-')[0].ToLowerInvariant();
        var result = new List<string>();
        if (IrregularForms.TryGetValue(lang, out var forms) && forms.TryGetValue(s, out var irregular))
            result.Add(irregular);
        if (lang == "en")
            result.AddRange(EnglishEndings(s));
        return [.. result.Where(c => c.Length > 1 && c != s).Distinct(StringComparer.Ordinal)];
    }

    // -s/-es/-ies, -ed/-ied with a dropped e or a doubled consonant, -ing likewise ("stopped", "making", "running").
    private static IEnumerable<string> EnglishEndings(string s)
    {
        if (s.EndsWith("ies")) yield return s[..^3] + "y";
        if (s.EndsWith("es")) yield return s[..^2];
        if (s.EndsWith('s') && !s.EndsWith("ss")) yield return s[..^1];
        if (s.EndsWith("ied")) yield return s[..^3] + "y";
        foreach (var ending in new[] { "ed", "ing" })
        {
            if (!s.EndsWith(ending)) continue;
            var stem = s[..^ending.Length];
            yield return stem;
            yield return stem + "e";
            if (stem.Length > 2 && stem[^1] == stem[^2]) yield return stem[..^1];
        }
    }
}
