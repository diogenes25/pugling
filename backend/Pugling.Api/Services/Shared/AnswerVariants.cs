using System.Text.RegularExpressions;

namespace Pugling.Api.Services.Shared;

/// <summary>
/// The single meanings a word-list entry stands for (B-462). A textbook word list packs several meanings and
/// optional parts into one entry - "sobald, sowie", "antworten (auf); erwidern, entgegnen", "Aha! / Verstehe.",
/// "the best thing about ..." - and the store keeps the entry as the book prints it. A child who types one of
/// the meanings knows the word; asking for the whole entry with its punctuation measures copying, not vocabulary.
/// Only applied where <see cref="ContentItem.MeaningsSeparable"/> says so: in a sentence (translation, cloze) a
/// comma is part of the one answer.
/// </summary>
public static partial class AnswerVariants
{
    // Past this many forms of one meaning only "all kept" and "all dropped" are built - they multiply per bracket.
    private const int MaxForms = 16;

    // A closing dot after one of these is an abbreviation of the word list, not the end of a sentence.
    private static readonly HashSet<string> Abbreviations = new(StringComparer.OrdinalIgnoreCase)
    {
        "sb", "sth", "so", "jd", "jdm", "jdn", "jds", "etw", "usw", "etc",
    };

    // B-626: a slot of the word list ("sth.", "qc") may be dropped from an answer only as a whole word - the list is
    // shared with the creator agent, which must never make one part of an answer.
    private static bool IsPlaceholder(string token) => WordListPlaceholders.IsPlaceholder(token);

    /// <summary>
    /// Which characters of an entry are accessories the child need not type (B-626): bracketed parts including their
    /// brackets, and slot words outside brackets. The letter-box mask and the comparison share this knowledge, so a
    /// card never shows a fixed "sth." that the grader demands, nor a box for one it forgives.
    /// </summary>
    public static bool[] AccessoryMask(string entry)
    {
        var mask = new bool[entry.Length];
        var depth = 0;
        for (var i = 0; i < entry.Length; i++)
        {
            if (entry[i] == '(') depth++;
            if (depth > 0) mask[i] = true;
            if (entry[i] == ')' && depth > 0) depth--;
        }
        for (var i = 0; i < entry.Length;)
        {
            if (char.IsWhiteSpace(entry[i])) { i++; continue; }
            var start = i;
            while (i < entry.Length && !char.IsWhiteSpace(entry[i])) i++;
            if (!mask[start..i].Any(m => m) && IsPlaceholder(entry[start..i]))
                Array.Fill(mask, true, start, i - start);
        }
        return mask;
    }

    /// <summary>
    /// Every answer that counts for <paramref name="expected"/>, raw (the grader normalizes): the entry itself,
    /// each meaning between <c>;</c>, a spaced <c>/</c> and <c>,</c>, each with its bracketed parts kept or left
    /// out, without ellipsis and closing punctuation.
    /// </summary>
    public static IReadOnlyList<string> Of(string expected)
    {
        var variants = new List<string> { expected };
        foreach (var meaning in Meanings(expected))
        {
            foreach (var form in OptionalParts(meaning))
            {
                foreach (var bare in WithoutEllipsis(form))
                {
                    if (bare.Length > 0 && !variants.Contains(bare)) variants.Add(bare);
                    // B-626: the slots may be left out as a whole ("marcher sur qc" -> "marcher sur").
                    var core = WordListPlaceholders.Core(bare);
                    if (core.Length > 0 && !variants.Contains(core)) variants.Add(core);
                }
            }
        }
        return variants;
    }

    /// <summary>
    /// What a child copies of an entry after a miss (the tower game's copy step): the first meaning without its
    /// accessories (<see cref="AccessoryMask"/>), ellipsis and closing punctuation - "the tropics (pl.)" is copied as
    /// "the tropics", "(to) point sth. out (to sb.)" as "point out". Copying the explanations measures copying, and the
    /// game's keyboard has no brackets. The form is one of the answers <see cref="Of"/> accepts.
    /// </summary>
    public static string CopyForm(string entry)
    {
        var first = SplitOutsideBrackets(entry, IsSegmentSeparator)[0];
        var accessory = AccessoryMask(first);
        var kept = new string([.. first.Where((_, i) => !accessory[i])]);
        var core = WithoutEllipsis(kept).First();
        return core.Length > 0 ? core : entry.Trim();
    }

    /// <summary>
    /// The whole entry in every form <see cref="Of"/> accepts for it - brackets kept or dropped, slots left out - but none
    /// of its single meanings. What counts when a child types the entire entry in one line (B-625): "turn sth. up / down"
    /// for "(to) turn sth. up/down" is every part at once, while "turn sth. up" alone is one part of two.
    /// </summary>
    public static IReadOnlyList<string> WholeForms(string entry)
    {
        var forms = new List<string> { entry };
        foreach (var form in OptionalParts(entry))
        {
            foreach (var bare in WithoutEllipsis(form))
            {
                if (bare.Length > 0 && !forms.Contains(bare)) forms.Add(bare);
                var core = WordListPlaceholders.Core(bare);
                if (core.Length > 0 && !forms.Contains(core)) forms.Add(core);
            }
        }
        return forms;
    }

    /// <summary>
    /// The parts of an entry the child types one field each (B-625): the meanings <see cref="Meanings"/> separates, and
    /// each form of a slash between two words ("(to) turn left/right" → "(to) turn left", "(to) turn right", decision 8).
    /// Equal parts are one ("sévère / sévère", decision 5); a part that is only slots stays with the part before it
    /// ("connaître qn / qc" is one part, decision 6). A slash inside brackets is a choice and one between two slots is an
    /// accessory - neither splits. An entry without separators is its own single part. The card's masks and the grading
    /// both read this one function, so a card never shows three fields where four are expected.
    /// </summary>
    public static IReadOnlyList<string> Parts(string entry)
    {
        var pieces = new List<string>();
        foreach (var segment in SplitOutsideBrackets(entry, IsSegmentSeparator))
        {
            var meanings = IsOnePhrase(segment) ? [segment] : SplitOutsideBrackets(segment, (s, i) => s[i] == ',');
            foreach (var meaning in meanings)
            {
                var trimmed = meaning.Trim();
                if (trimmed.Length == 0) continue;
                // Decision 6: a slot-only part ("qc") is the accessory of its neighbour, not a form of its own.
                if (pieces.Count > 0 && WordListPlaceholders.Core(trimmed).Length == 0)
                {
                    pieces[^1] = $"{pieces[^1]} / {trimmed}";
                    continue;
                }
                pieces.AddRange(SlashForms(trimmed));
            }
        }
        var parts = new List<string>();
        foreach (var piece in pieces)
        {
            if (!parts.Any(p => StageMechanics.Normalize(p) == StageMechanics.Normalize(piece))) parts.Add(piece);
        }
        return parts.Count > 0 ? parts : [entry];
    }

    // B-625/8: a slash without spaces joins one word on each side - "left/right" in "turn left/right" gives two forms.
    // Outside brackets only, and not between slots ("qn/qc"); every form of the first such word, then of the next.
    private static IEnumerable<string> SlashForms(string meaning)
    {
        var depth = 0;
        for (var i = 0; i < meaning.Length; i++)
        {
            if (meaning[i] == '(') depth++;
            else if (meaning[i] == ')' && depth > 0) depth--;
            else if (depth == 0 && meaning[i] == '/' && i > 0 && i < meaning.Length - 1
                && !char.IsWhiteSpace(meaning[i - 1]) && !char.IsWhiteSpace(meaning[i + 1]))
            {
                var start = meaning.LastIndexOfAny([' ', '\t', '('], i) + 1;
                var end = meaning.IndexOfAny([' ', '\t', ')'], i);
                if (end < 0) end = meaning.Length;
                var word = meaning[start..end];
                if (WordListPlaceholders.IsPlaceholder(word)) continue;
                var head = meaning[..start];
                var tail = meaning[end..];
                return word.Split('/', StringSplitOptions.RemoveEmptyEntries)
                    .SelectMany(choice => SlashForms(head + choice + tail));
            }
        }
        return [meaning];
    }

    private static IEnumerable<string> Meanings(string expected)
    {
        yield return expected;
        foreach (var segment in SplitOutsideBrackets(expected, IsSegmentSeparator))
        {
            // B-625/6, risk 4: a meaning that is only slots ("qc" of "connaître qn / qc") is no meaning of its own.
            if (WordListPlaceholders.Core(segment).Length == 0) continue;
            yield return segment;
            if (IsOnePhrase(segment)) continue;
            foreach (var meaning in SplitOutsideBrackets(segment, (s, i) => s[i] == ','))
            {
                if (WordListPlaceholders.Core(meaning).Length > 0) yield return meaning;
            }
        }
    }

    // Where a comma separates nothing: a sentence ("Ja, bitte."), and a pattern with a slot ("Es war schade,
    // dass ...") - half of it is no meaning, "dass" must not count for it.
    private static bool IsOnePhrase(string segment)
    {
        if (segment.Contains("...") || segment.Contains('…')) return true;
        var closing = segment.TrimEnd();
        if (closing.EndsWith('!') || closing.EndsWith('?')) return true;
        if (!closing.EndsWith('.')) return false;
        // Any whitespace, like the separator below (B-521): "Gebäude" + NBSP + "usw." ends on the abbreviation too.
        var lastWord = Regex.Split(closing[..^1], @"[\s,()]").LastOrDefault() ?? "";
        return !Abbreviations.TryGetValue(lastWord, out _);
    }

    // Any whitespace around the slash (char.IsWhiteSpace - a U+FEFF does not count, unlike in Normalize): "Aha!" + NBSP + "/ Verstehe." is two meanings too (B-501).
    private static bool IsSegmentSeparator(string s, int i) =>
        s[i] == ';' || (s[i] == '/' && i > 0 && i < s.Length - 1 && char.IsWhiteSpace(s[i - 1]) && char.IsWhiteSpace(s[i + 1]));

    // A separator inside brackets belongs to the bracket: "an sein (Radio, Licht usw.)" is one meaning.
    private static List<string> SplitOutsideBrackets(string s, Func<string, int, bool> isSeparator)
    {
        var parts = new List<string>();
        var depth = 0;
        var start = 0;
        for (var i = 0; i < s.Length; i++)
        {
            if (s[i] == '(') depth++;
            else if (s[i] == ')' && depth > 0) depth--;
            else if (depth == 0 && isSeparator(s, i))
            {
                parts.Add(s[start..i]);
                start = i + 1;
            }
        }
        parts.Add(s[start..]);
        return parts;
    }

    // "(to) reply (to)" -> to reply to, reply to, to reply, reply. A slash inside the bracket lists choices:
    // "stay (at/with)" -> stay, stay at, stay with.
    private static IEnumerable<string> OptionalParts(string meaning)
    {
        var groups = Bracketed().Matches(meaning);
        if (groups.Count == 0) return [meaning];

        // Per bracket: left out, kept whole, or one of its slash-separated choices.
        var choices = groups.Select(g => (string[])[" ", g.Groups[1].Value, .. g.Groups[1].Value.Split('/')])
            .Select(c => c.Distinct().ToArray()).ToList();
        if (choices.Aggregate(1L, (n, c) => n * c.Length) > MaxForms)
            return [Bracketed().Replace(meaning, "$1"), Bracketed().Replace(meaning, " ")];

        IEnumerable<string[]> picks = [[]];
        foreach (var options in choices)
            picks = [.. picks.SelectMany(p => options.Select(o => (string[])[.. p, o]))];
        return picks.Select(pick =>
        {
            var index = 0;
            return Bracketed().Replace(meaning, _ => pick[index++]);
        });
    }

    // A form without its ellipsis and closing punctuation, once with the comma at the slot kept and once without
    // (B-1544): "non solum …, sed etiam" -> "non solum, sed etiam" and "non solum sed etiam". The comma goes at the end
    // too: what is left of "Und überhaupt, ..." is the phrase, not the phrase plus a comma.
    private static IEnumerable<string> WithoutEllipsis(string form)
    {
        static string Bare(string s) => Collapse(s).Replace(" ,", ",").TrimEnd('.', '!', '?', ',', ' ');
        yield return Bare(form.Replace("...", " ").Replace("…", " "));
        yield return Bare(StageMechanics.DropEllipsis(form));
    }

    private static string Collapse(string s) =>
        string.Join(' ', s.Split(' ', StringSplitOptions.RemoveEmptyEntries));

    [GeneratedRegex(@"\(([^()]*)\)")]
    private static partial Regex Bracketed();

    /// <summary>
    /// <paramref name="normalized"/> with every English slot in its school abbreviation written as the bare slot (B-990):
    /// "smb", "smbd", "sbd" → "sb", "smth", "smt", "s.th." → "sth", each with or without its dot, and "sb."/"sth." lose
    /// theirs too. Applied to both sides of a comparison, a child who types the slot in its own spelling knows the phrase,
    /// while a person slot stays apart from a thing slot. Deliberately not <see cref="WordListPlaceholders"/>: that list
    /// describes the word list and is shared with the creator agent, these are only ways to type it. "so" is no
    /// abbreviation here, it is a word.
    /// </summary>
    public static string CanonicalSlots(string normalized) =>
        ChildSlot().Replace(normalized, m => m.Groups["thing"].Success ? "sth" : "sb");

    /// <summary>
    /// A form from <see cref="CanonicalSlots"/> with every slot replaced by one neutral mark: two answers that differ only
    /// in the slot's kind ("turn to sth" and "turn to sb") are equal here (B-994).
    /// </summary>
    public static string MaskSlots(string canonical) => CanonicalSlot().Replace(canonical, "\u0001");

    // B-1152: the French (qn, qc) and German (jd, jdm, jdn, jds, etw) slots are masked as printed, so a swapped kind is no
    // spelling slip there either. Only the mask: their school abbreviations are not mapped (B-990 AK 6).
    [GeneratedRegex(@"(?<![\p{L}\p{N}.])(?:sth|sb|qc|qn|etw|jd[mns]?)(?![\p{L}\p{N}])", RegexOptions.CultureInvariant)]
    private static partial Regex CanonicalSlot();

    // Whole words only: not inside a word ("smbx"), and not the tail of a dotted abbreviation ("s.o.sb").
    [GeneratedRegex(@"(?<![\p{L}\p{N}.])(?:(?<thing>smth|smt|sth|s\.th)|smbd|smb|sbd|sb)\.?(?![\p{L}\p{N}])",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ChildSlot();
}
