using Pugling.Api.Models;

namespace Pugling.Api.Services.Shared;

/// <summary>
/// Grades the answers submitted by the child against the stored solution – the one shared
/// comparison rule for the final tests (vocabulary/matching/cloze) and the Leitner practice loop
/// (<c>/review</c>). Stateless and without DB access; text comparisons go through
/// <see cref="StageMechanics.Normalize"/> (what it forgives is listed there).
/// </summary>
public partial class AnswerGrader
{
    /// <summary>
    /// A typed answer against a content atom: its solution or any accepted alternative, each with the atom's article
    /// tolerance (<see cref="ContentItem.ArticleOptionalIn"/>) and, for a word-list entry, each single meaning of it
    /// (<see cref="ContentItem.MeaningsSeparable"/>). The one entry point for every place that grades an atom
    /// (practice, test, preview, set matching), so the rule cannot differ between practice and test.
    /// A number atom (<see cref="ContentItem.Numeric"/>, B-639) is compared as a number instead, with its tolerance, and a
    /// set atom (<see cref="ContentItem.NumericSet"/>, B-710) as a solution set.
    /// </summary>
    public bool Matches(string? given, ContentItem item) =>
        item.NumericSet is { } set ? NumericAnswer.MatchesSet(given, set.Values, set.Tolerance)
        : item.Numeric is { } number ? NumericAnswer.Matches(given, number.Value, number.Tolerance)
        : item.GradedAnswers().Any(a => Matches(given, a, item.ArticleOptionalIn));

    /// <summary>
    /// A typed answer on a writing stage (letter boxes, free text, dictation; B-625). <paramref name="fieldParts"/> are the
    /// parts the card asked one field each (<see cref="PositionPlayService.FieldParts"/>) - <c>null</c> for a card that
    /// showed one field, which is graded by <see cref="Matches(string?, ContentItem)"/> as before. Otherwise every part is
    /// asked, in any order: the fields come joined by <c>" / "</c> - the way the client sends and the server stores them -
    /// and each field may hit one part not yet hit (a maximum matching, so "quel", "quel" against four forms hits once, and
    /// a field fitting two parts never blocks another). More filled fields than parts are guesses, not forms: right only as
    /// the whole entry, never half. The whole entry or an accepted alternative typed in one line still counts. On a
    /// lenient position (<paramref name="accentLenient"/>, B-1460) a field wrong only in its accents counts toward the
    /// half, never toward right. Where the rule ends: what a partial hit costs is the caller's decision (practice counts at
    /// least half as half, the test does not).
    /// </summary>
    public TypedGrade GradeTyped(string? given, ContentItem item, IReadOnlyList<string>? fieldParts, bool accentLenient)
    {
        if (fieldParts is not { Count: > 1 } parts) return new TypedGrade(Matches(given, item), null, 0, 1, 0, false);
        var fields = Fields(given, parts.Count);
        var expected = parts.Select(p => item with { Answer = p, AcceptedAnswers = [p] }).ToList();
        var fits = fields.Select(f => expected.Select(e => Matches(f, e)).ToArray()).ToArray();
        var partOf = MaximumMatching(fits, parts.Count);
        var hitFields = new bool[fields.Count];
        foreach (var f in partOf.Where(f => f >= 0)) hitFields[f] = true;
        var hits = partOf.Count(f => f >= 0);
        var halfHits = accentLenient
            ? MaximumMatching(fields.Select((f, i) => expected.Select((e, p) => fits[i][p] || IsAccentSlip(f, e)).ToArray())
                .ToArray(), parts.Count).Count(f => f >= 0)
            : hits;
        var overflow = fields.Count(f => !string.IsNullOrWhiteSpace(f)) > parts.Count;
        // The entire entry (or an accepted alternative) typed in one line is every part at once - B-993's spaced slash
        // ("turn sth. up / down") included, which no field split can read back.
        var whole = item.AcceptedAnswers.SelectMany(AnswerVariants.WholeForms).Any(a => Matches(given, a, item.ArticleOptionalIn));
        return new TypedGrade((hits == parts.Count && !overflow) || whole, hitFields, hits, parts.Count, halfHits, overflow);
    }

    /// <summary>
    /// The answer as graded and stored (B-625): the fields of a card with several fields joined by <c>" / "</c> - the way
    /// the entry itself is written - or the single text when no fields were sent. One text, so history, test result and
    /// mixed review recompute the same grade from what was stored.
    /// </summary>
    public static string? Joined(string? givenAnswer, IReadOnlyList<string>? givenParts) =>
        givenParts is not { Count: > 0 } parts ? givenAnswer
        // No field filled is no answer, as an empty text is (B-433), not " /  / ".
        : parts.All(string.IsNullOrWhiteSpace) ? ""
        : string.Join(" / ", parts.Select(p => (p ?? "").Trim()));

    // The fields of a joined answer: split where the client joined them. A slot-only piece ("qc" of "connaître qn / qc")
    // was never a field of its own - it rejoins its neighbour, as AnswerVariants.Parts keeps it. A single field typed as
    // the whole entry ("quel, quelle, quels, quelles") is split like the entry, so typing everything in one line counts.
    private static List<string> Fields(string? given, int partCount)
    {
        var text = given ?? "";
        var fields = new List<string>();
        foreach (var piece in JoinedField().Split(text))
        {
            if (fields.Count > 0 && piece.Trim().Length > 0 && WordListPlaceholders.Core(piece.Trim()).Length == 0)
                fields[^1] = $"{fields[^1]} / {piece.Trim()}";
            else fields.Add(piece);
        }
        if (fields.Count == 1 && partCount > 1) fields = [.. AnswerVariants.Parts(text)];
        return fields;
    }

    // Which field each part got (-1: none), as large as possible.
    private static int[] MaximumMatching(bool[][] fits, int partCount)
    {
        var partOf = new int[partCount];
        Array.Fill(partOf, -1);
        for (var f = 0; f < fits.Length; f++) Augment(f, fits, partOf, new bool[partCount]);
        return partOf;
    }

    // Kuhn's augmenting path: a handful of parts, so the quadratic search is free.
    private static bool Augment(int field, bool[][] fits, int[] partOf, bool[] seen)
    {
        for (var p = 0; p < partOf.Length; p++)
        {
            if (!fits[field][p] || seen[p]) continue;
            seen[p] = true;
            if (partOf[p] < 0 || Augment(partOf[p], fits, partOf, seen))
            {
                partOf[p] = field;
                return true;
            }
        }
        return false;
    }

    [System.Text.RegularExpressions.GeneratedRegex(@"\s/\s")]
    private static partial System.Text.RegularExpressions.Regex JoinedField();

    /// <summary>
    /// Text answer against one expected solution. An empty input is never correct. With
    /// <paramref name="articleOptionalIn"/> (the language of the expected answer, B-421) a leading article of that
    /// language may be left out - the meter is the word, not typing discipline. Only leaving it out is forgiven: an
    /// added or a different article is still wrong. A slot typed in a school abbreviation ("smb" for "sb.") is the slot
    /// (<see cref="AnswerVariants.CanonicalSlots"/>, B-990) - here, so practice, test and preview cannot differ.
    /// </summary>
    public bool Matches(string? given, string expected, string? articleOptionalIn)
    {
        var g = Comparable(given);
        if (g.Length == 0) return false;
        var e = Comparable(expected);
        return g == e
            || (articleOptionalIn is { } language && StageMechanics.WithoutLeadingArticle(e, language) == g);
    }

    /// <summary>
    /// Is a wrong typed answer the right word, misspelled (B-524)? Display only: the grading stays binary, because a
    /// misspelled word is not known yet - the category tells the supervisor whether the child lacks words or spelling.
    /// <para>
    /// Close enough means an edit distance (adjacent swaps count as one) of at most 1 for solutions up to five
    /// letters and at most 2 above. And no solution of another atom of the same exercise may be at least as close:
    /// "racist" in the gap for "racism" is one letter off, but it is the neighbouring word, not a spelling slip.
    /// </para>
    /// </summary>
    /// <param name="given">The child's answer.</param>
    /// <param name="item">The atom the answer was given for.</param>
    /// <param name="siblings">All atoms of the exercise; <paramref name="item"/> may be among them.</param>
    public bool IsMisspelled(string? given, ContentItem item, IReadOnlyList<ContentItem> siblings)
    {
        var g = Comparable(given);
        // A wrong number is another number, not a spelling slip - "2,4" is one character off "2,5" (B-639).
        if (g.Length == 0 || item.IsNumber || Matches(given, item)) return false;
        var own = Spellings(item, item).ToHashSet();
        if (own.Count == 0) return false;
        var nearest = own.Min(a => Distance(g, a));
        if (!own.Any(a => Distance(g, a) == nearest && nearest <= (a.Length <= 5 ? 1 : 2))) return false;
        // B-994: the distance is the slot's kind ("turn to sth" for "turn to sb"): the child does not know the phrase fully
        // (B-990, decision 3), which is no spelling slip. Swapping the kind costs 2, the whole tolerance, so only a pure swap
        // reaches this line.
        if (own.Any(a => Distance(g, a) == nearest
                && Distance(AnswerVariants.MaskSlots(g), AnswerVariants.MaskSlots(a)) < nearest)) return false;
        // Another atom's solution that is just as close makes the answer a different word, not a spelling slip.
        // Solutions shared with the asked atom are its own and do not compete.
        return !siblings.Where(s => s.Index != item.Index)
            .SelectMany(s => Spellings(s, item))
            .Where(a => !own.Contains(a))
            .Any(a => Distance(g, a) <= nearest);
    }

    /// <summary>
    /// Is a wrong typed answer right but for its diacritics (B-624)? "ecole" for "école", "Strasse" never for "Straße":
    /// only marks on or under a letter are folded away (é/è/ê → e, ç → c, ü → u, ñ → n), a wrong, missing or swapped
    /// letter - ß, œ and æ included, which do not decompose - stays a miss. Measured after the full
    /// <see cref="Matches(string?, ContentItem)"/> rule (article, meanings, alternatives), so it holds exactly where the
    /// answer is wrong as typed and right once folded. Grading itself stays binary here; what a slip costs is the caller's
    /// decision (practice counts it half, the test does not ask).
    /// <para>
    /// Unlike <see cref="IsMisspelled"/> there is no check against the exercise's other atoms: "ou" (or) typed for "où"
    /// (where) counts as a slip even when "ou" is a card of its own - by decision 2 the rule is the characters, and the
    /// half still does not move the box up.
    /// </para>
    /// </summary>
    public bool IsAccentSlip(string? given, ContentItem item)
    {
        var g = Comparable(given);
        if (g.Length == 0 || item.IsNumber || Matches(given, item)) return false;
        var folded = WithoutDiacritics(g);
        return Spellings(item, item).Any(a => WithoutDiacritics(a) == folded);
    }

    /// <summary>
    /// The spelling side of an error kind (B-732): <see cref="AnswerErrorKind.Accent"/> before
    /// <see cref="AnswerErrorKind.Typo"/>, because a missing accent is also one letter off and would otherwise always pass
    /// as a typo. <c>null</c> when the wrong answer is neither - another word or none, which only the store can tell apart
    /// (<see cref="AnswerErrorClassifier"/>). The two rules are the ones above, so the stored kind cannot drift from the
    /// slip practice counts half and the "misspelled" the result screen shows.
    /// </summary>
    public AnswerErrorKind? SpellingSlip(string? given, ContentItem item, IReadOnlyList<ContentItem> siblings) =>
        IsAccentSlip(given, item) ? AnswerErrorKind.Accent
        : IsMisspelled(given, item, siblings) ? AnswerErrorKind.Typo
        : null;

    // Canonical decomposition, then every combining mark dropped. Letters that do not decompose (ß, œ, æ, ø) are kept.
    private static string WithoutDiacritics(string s)
    {
        var decomposed = s.Normalize(System.Text.NormalizationForm.FormD);
        var kept = decomposed.Where(c => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c)
            != System.Globalization.UnicodeCategory.NonSpacingMark);
        return string.Concat(kept).Normalize(System.Text.NormalizationForm.FormC);
    }

    // What every comparison of this class sees of a text: normalized, and a slot in a school abbreviation written as the
    // slot (B-990). One helper, so the spelling categories measure against the same form Matches judged.
    private static string Comparable(string? text) => AnswerVariants.CanonicalSlots(StageMechanics.Normalize(text));

    // The normalized solutions of an atom, each also without its leading article where the asked atom forgives one -
    // the same tolerance Matches grants: "chein" for "le chien" is measured against "chien", not against the article.
    private static IEnumerable<string> Spellings(ContentItem atom, ContentItem asked)
    {
        foreach (var a in atom.GradedAnswers().Select(Comparable).Where(a => a.Length > 0))
        {
            yield return a;
            if (asked.ArticleOptionalIn is { } language && StageMechanics.WithoutLeadingArticle(a, language) is { } bare)
                yield return bare;
        }
    }

    // Optimal string alignment distance: insertions, deletions, substitutions and swaps of two adjacent letters each
    // cost one - "heiht"/"height" is one, and so is the classic swap "recieve"/"receive".
    private static int Distance(string a, string b)
    {
        var d = new int[a.Length + 1, b.Length + 1];
        for (var i = 0; i <= a.Length; i++) d[i, 0] = i;
        for (var j = 0; j <= b.Length; j++) d[0, j] = j;
        for (var i = 1; i <= a.Length; i++)
        {
            for (var j = 1; j <= b.Length; j++)
            {
                var cost = a[i - 1] == b[j - 1] ? 0 : 1;
                d[i, j] = Math.Min(Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1), d[i - 1, j - 1] + cost);
                if (i > 1 && j > 1 && a[i - 1] == b[j - 2] && a[i - 2] == b[j - 1])
                    d[i, j] = Math.Min(d[i, j], d[i - 2, j - 2] + 1);
            }
        }
        return d[a.Length, b.Length];
    }

    /// <summary>A gap: not empty and matches the solution or a stored alternative.</summary>
    public bool MatchesGap(Gap gap, string? given)
    {
        var g = StageMechanics.Normalize(given);
        return g.Length > 0 && (g == StageMechanics.Normalize(ClozeGaps.SolutionOf(gap, gap.Answer))
            || (gap.Alternatives?.Any(a => StageMechanics.Normalize(a) == g) ?? false));
    }
}

/// <summary>
/// The grade of a typed answer (<see cref="AnswerGrader.GradeTyped"/>). <paramref name="Fields"/> says per field whether it
/// hit a part - <c>null</c> for a card of one field; <paramref name="Hits"/> of <paramref name="Parts"/> were hit.
/// <paramref name="HalfHits"/> adds the fields wrong only in their accents on a lenient position (B-1460);
/// <paramref name="Overflow"/> says more fields were filled than the entry has parts.
/// </summary>
public record TypedGrade(bool Correct, IReadOnlyList<bool>? Fields, int Hits, int Parts, int HalfHits, bool Overflow)
{
    /// <summary>
    /// A partial answer of several parts with at least half of them hit (B-625, decision 3) - practice counts it half like
    /// an accent slip (B-624); the test grades it wrong. Guesses beyond the parts never count half.
    /// </summary>
    public bool AtLeastHalf => Fields is not null && !Correct && !Overflow && HalfHits * 2 >= Parts;
}
