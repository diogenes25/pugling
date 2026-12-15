using System.Text.Json;
using Pugling.Client;

namespace Pugling.Agent.Creator.Briefing;

/// <summary>
/// Assembles the <see cref="CreatorBriefing"/>: the <b>profile</b> and the textbook units from the
/// <b>creator</b>, catalog and vocabulary also from the creator, child profile and textbooks from the
/// <b>supervisor</b>, learning progress from the <b>student</b> read views.
/// <para>
/// The child part is <b>optional</b>, and a permission question hangs on that: only someone who names a
/// child needs an account that supervises this child. General catalog exercises need only the creator
/// role - so supervisor and student views are queried here only when a child is set.
/// </para>
/// </summary>
public sealed class BriefingBuilder(CreatorApi creator, SupervisorApi supervisor, StudentApi student)
{
    /// <summary>At most this many weak words go into the prompt - more would overload local models.</summary>
    private const int MaxWeakWords = 15;

    /// <summary>The exercise types built from words; only they get a slice of the unit's word list.</summary>
    private static readonly HashSet<string> WordTypes = new(["Vocabulary", "Translation"], StringComparer.OrdinalIgnoreCase);

    /// <summary>Builds the briefing for a request.</summary>
    public async Task<CreatorBriefing> BuildAsync(GenerationRequest request, CancellationToken ct = default)
    {
        // Weak words are what tailors an exercise to one child; `--general` is the promise that it is tailored to
        // nobody. Silently honoring one of the two would break the other (B-279, the line of B-21 AC 4).
        if (request.General && request.UseWeakWords)
            throw new AgentUsageException(
                "--use-weak passt nicht zu --general: die schwach beherrschten Wörter gehören zu einem Kind, "
                + "eine allgemeine Übung ist für keines zugeschnitten.");

        var subject = await creator.GetSubjectAsync(request.SubjectId, ct);
        // The series reaches here unchecked when --series and --series-unit are both given: a typo is a usage
        // error, not a raw 404 (B-307, the sibling of B-301 in `fill`).
        TextbookSeriesResponse targetSeries;
        try
        {
            targetSeries = await creator.GetSeriesAsync(request.SeriesId, ct);
        }
        catch (PuglingApiException ex) when (ex.StatusCode is System.Net.HttpStatusCode.NotFound)
        {
            throw new AgentUsageException($"Reihe {request.SeriesId} gibt es nicht – prüfe die Id im Vater-Web.");
        }
        var targetUnit = (await creator.ListUnitsAsync(request.SeriesId, ct: ct))
            .FirstOrDefault(u => u.Id == request.SeriesUnitId)
            ?? throw new AgentUsageException(
                $"Unit {request.SeriesUnitId} gehört nicht zu Reihe {request.SeriesId} ({targetSeries.Name}).");

        // The material is where the exercise goes - the series and unit decided once in the request (B-484). Reading it
        // from the profile's or the child's book again was a second decision that could name another work.
        if (request.UnitId is int named && named != targetUnit.Id)
            throw new AgentUsageException(
                $"Unit {named} ist nicht die Unit {targetUnit.Id}, in der die Übung entsteht – der Stoff kommt aus "
                + "der Unit, in der sie liegt; gib nur eine an.");
        // The subject is the work's: word lists, the exercise search and grammar topics are all read by it (B-488).
        if (targetSeries.SubjectId is int seriesSubject && seriesSubject != request.SubjectId)
            throw new AgentUsageException(
                $"Fach {request.SubjectId} ist nicht das Fach der Reihe {targetSeries.Id} ({targetSeries.Name}, "
                + $"{targetSeries.SubjectName}) – die Übung gehört zum Fach des Werks, in dem sie liegt; setze dieses Fach.");

        var child = request.ChildId is int childId ? await LoadChildAsync(childId, ct) : null;
        var profile = await ResolveProfileAsync(request, targetSeries, subject, ct);
        // Explicitly set languages beat the profile; without either, the usual defaults apply.
        var sourceLang = request.SourceLang ?? profile?.SourceLang ?? "en";
        var targetLang = request.TargetLang ?? profile?.TargetLang ?? "de";
        // Weak words only of THIS exercise's language pair (B-21): they become required vocabulary, and a child
        // learning two languages would otherwise get French words forced into an English exercise. Loaded after
        // the profile because the pair can come from it - and after the child, whose visibility check gives the
        // readable error.
        if (child is not null && request.UseWeakWords)
            child = child with
            {
                WeakWords = await student.ListWordMasteryAsync(child.ChildId, onlyWeak: true, take: MaxWeakWords,
                    sourceLang: sourceLang, targetLang: targetLang, ct: ct),
            };
        // A school test is a sentence card per gap (B-1421): a weak word that already has one in the catalog needs no
        // second, and the card does not lift the word out of the weak list (B-650 decision 8), so it would come back daily.
        var carded = 0;
        if (child is not null && request.SchoolTest && child.WeakWords.Count > 0)
        {
            var uncarded = await WithoutSentenceCardAsync(child.WeakWords, ct);
            carded = child.WeakWords.Count - uncarded.Count;
            child = child with { WeakWords = uncarded };
        }

        // Existing titles go into the prompt as "do not repeat" - that prevents near-duplicates.
        var existing = await creator.SearchExercisesAsync(subjectId: request.SubjectId,
            seriesUnitId: request.SeriesUnitId, take: 50, ct: ct);

        // Vocabulary priority: explicitly given > the child's weak words > (empty, then the model picks).
        IReadOnlyList<string> requiredWords = request.Words.Count > 0
            ? request.Words
            : [.. (child?.WeakWords ?? []).Select(w => w.Word)];

        // The unit's word list and grammar topics are read, not generated: both are fixed by the book.
        var (pool, wordLists) = await LoadUnitVocabularyAsync(request, existing, ct);
        // Only the word-practicing types get a slice: a cloze or grammar part has a grammar focus, and ten word
        // pairs beside it would only pull the text towards vocabulary.
        // The school test (B-524) is a word test in cloze form: its gaps are the unit's words, so it takes a slice too.
        // From weak words it is a sentence card per word (B-1421): filling up from the unit would return the very words the
        // selection left out, so the slice is the weak words alone and the pipeline shortens the test to them.
        IReadOnlyList<string> weakWords = [.. (child?.WeakWords ?? []).Select(w => w.Word)];
        // B-1151: a pair a child reported as wrongly translated is not offered to a new slice. Read before the dressing below
        // only needs the child as it is, so the feedback is loaded here once and carried into the briefing.
        var dressedForFeedback = request.General ? null : child;
        var feedback = await LoadFeedbackAsync(existing, child, dressedForFeedback, ct);
        var slicePool = UnitVocabulary.WithoutReported(pool, feedback.Notes);
        var wordPairs = request.SchoolTest && request.UseWeakWords
            ? UnitVocabulary.WeakOnly(slicePool, weakWords, request.ItemCount)
            : WordTypes.Contains(request.TypeKey) || request.SchoolTest
            ? UnitVocabulary.Slice(slicePool, weakWords, request.ItemCount, request.Part)
            : [];
        // The unit's new grammar first: a plan rotates its grammar parts over this list from the top (B-471).
        var grammarLabels = targetUnit.GrammarTopicIds.Count == 0
            ? []
            : GrammarOrder.NewMaterialFirst((await creator.ListGrammarTopicsAsync(subjectId: subject.Id, ct: ct))
                .Where(t => targetUnit.GrammarTopicIds.Contains(t.Id))
                .Select(t => t.Label)
                .ToList(), targetUnit.Grammar);

        // The same `--general` reading as the Child line below: what the briefing carries decides, not what
        // was typed - so a general exercise built from a child's material is dressed by --interests.
        var dressedChild = dressedForFeedback;
        var dressing = await ResolveInterestTagsAsync(request, dressedChild, ct);

        return new CreatorBriefing(
            Profile: profile is null ? null : Facts(profile),
            Material: new MaterialFacts(targetSeries.Name, targetSeries.PublisherName, targetSeries.Notes, targetUnit),
            // `--general` keeps the child's series and unit but drops the person: the subject matter is
            // right, the exercise stays usable for the shared catalog.
            Child: dressedChild,
            SubjectId: subject.Id,
            SubjectName: subject.Name,
            SeriesUnitId: targetUnit.Id,
            SeriesUnitLabel: targetUnit.Label,
            Topic: request.Topic,
            SourceLang: sourceLang,
            TargetLang: targetLang,
            ExistingExerciseTitles: [.. existing.Select(e => e.Title)],
            RequiredWords: requiredWords,
            InterestTagIds: [.. dressing.Select(t => t.Id)],
            // With a child its interests reach the prompt through ChildFacts; without one these labels are the only
            // way they do - tagging alone left the catalog claiming a dressing the exercise did not have (B-264).
            CatalogInterests: dressedChild is null ? [.. dressing.Select(t => t.Label)] : [],
            GrammarTopicIds: targetUnit.GrammarTopicIds,
            GrammarTopicLabels: grammarLabels,
            WordPairs: wordPairs,
            // The same threshold the vocabulary strategy applies to a slice: a list too short for one exercise is no
            // word list, and the plan generates instead.
            UnitWordLists: pool.Count >= Drafting.DraftRules.MinItems ? wordLists : [],
            Feedback: feedback,
            CardedWeakWords: carded,
            ClassTests: await LoadClassTestMistakesAsync(dressedChild, subject.Id, ct));
    }

    /// <summary>
    /// The weak words without those that have a sentence card anywhere in the catalog (B-1421 decision 2): a cloze gap of
    /// that word with a word-for-word line, whoever wrote it and whichever plan uses it. The store's usage view names the
    /// candidates; the gap itself decides, because the view also lists a cloze whose line merely glosses the word as a
    /// filler of another gap's sentence.
    /// </summary>
    private async Task<IReadOnlyList<WordMasteryResponse>> WithoutSentenceCardAsync(
        IReadOnlyList<WordMasteryResponse> weak, CancellationToken ct)
    {
        var configs = new Dictionary<int, ClozeConfig?>();
        var kept = new List<WordMasteryResponse>();
        foreach (var word in weak)
        {
            IReadOnlyList<VocabUsage> usage;
            try
            {
                usage = await creator.GetVocabularyUsageAsync(word.VocabularyId, ct);
            }
            catch (PuglingApiException ex) when (ex.StatusCode is System.Net.HttpStatusCode.NotFound)
            {
                usage = [];
            }

            var clozes = usage.Where(u => string.Equals(u.Type, "Cloze", StringComparison.OrdinalIgnoreCase))
                .Select(u => u.ExerciseId).Distinct().ToList();
            if (clozes.Count == 0)
            {
                kept.Add(word);
                continue;
            }

            var key = (await creator.GetVocabularyAsync(word.VocabularyId, ct)).Key;
            var carded = false;
            foreach (var exerciseId in clozes)
            {
                if (!configs.TryGetValue(exerciseId, out var config))
                    configs[exerciseId] = config = await ClozeConfigAsync(exerciseId, ct);
                if (config?.Gaps.Any(g => IsSentenceCardOf(g, key, word.VocabularyId)) != true) continue;
                carded = true;
                break;
            }
            if (!carded) kept.Add(word);
        }
        return kept;
    }

    // A gap is the word's sentence card when it carries a line and asks the word: by its store key, or - for a gap
    // written by hand without key - by the line's pair of the word spelling the gap's solution.
    private static bool IsSentenceCardOf(Gap gap, string key, int vocabularyId)
    {
        if (gap.Decoding is not { Count: > 0 } line) return false;
        if (string.Equals(gap.VocabKey, key, StringComparison.Ordinal)) return true;
        var solution = (gap.Form ?? gap.Answer).Trim();
        return solution.Length > 0 && line.Any(p => p.VocabularyId == vocabularyId
                                                    && string.Equals(p.LearningWord.Trim(), solution, StringComparison.OrdinalIgnoreCase));
    }

    // Read access to the catalog is global; an exercise deleted since the usage view was read simply has no card any more.
    private async Task<ClozeConfig?> ClozeConfigAsync(int exerciseId, CancellationToken ct)
    {
        try
        {
            var detail = await creator.GetExerciseDetailAsync(exerciseId, ct);
            return detail.Config.Deserialize<ClozeConfig>(PuglingJson.Options);
        }
        catch (PuglingApiException ex) when (ex.StatusCode is System.Net.HttpStatusCode.NotFound
                                                 or System.Net.HttpStatusCode.Forbidden)
        {
            return null;
        }
    }

    /// <summary>
    /// What children reported about the unit's exercises, cut to the reach of this request (B-630, B-623 decision 2):
    /// reasons that lie with the exercise for everyone, reasons that lie with a child only for that child - so
    /// `--general` and a profile run see only the former. <paramref name="child"/> is the loaded child (it grants reading
    /// the supervisor views), <paramref name="dressedChild"/> the one the content is tailored to (null under `--general`).
    /// <para>
    /// The reasons for everyone come from the creator's counted view, which covers every family's children but carries
    /// neither child nor text (decision 7); the card is read back from the side-effect-free preview check, which grades the
    /// cards in the order the feedback indexes them. That view needs write permission on the exercise. Where it is missing, the
    /// supervisor's view stands in with the reports of the account's own children - only with a child, because only then
    /// may the agent read supervisor views at all; `--general` keeps this, the reasons for everyone hold for every run.
    /// </para>
    /// </summary>
    private async Task<FeedbackFacts> LoadFeedbackAsync(IReadOnlyList<ExerciseSummary> unitExercises, ChildFacts? child,
        ChildFacts? dressedChild, CancellationToken ct)
    {
        if (unitExercises.Count == 0) return FeedbackFacts.None;
        var titles = unitExercises.ToDictionary(e => e.Id, e => e.Title);
        IReadOnlyList<FeedbackResponse> own = child is null
            ? []
            : [.. (await supervisor.ListFeedbackAsync(ct: ct)).Where(f => f.Reason is not null && titles.ContainsKey(f.ExerciseId))];

        var notes = new List<FeedbackNote>();
        // The child's own reasons: only its reports, and only reasons that lie with the child.
        if (dressedChild is not null)
            notes.AddRange(own.Where(f => f.ChildId == dressedChild.ChildId && f.Reach == FeedbackReach.ThisChild)
                .Select(f => new FeedbackNote(f.Reason!.Value, f.ExerciseTitle, Card(f.Cue, f.Solution), f.Count)));

        foreach (var exercise in unitExercises)
        {
            ExerciseFeedbackSummary summary;
            try
            {
                summary = await creator.GetFeedbackSummaryAsync(exercise.Id, ct);
            }
            catch (PuglingApiException ex) when (ex.StatusCode is System.Net.HttpStatusCode.Forbidden)
            {
                notes.AddRange(own.Where(f => f.ExerciseId == exercise.Id && f.Reach == FeedbackReach.Everyone)
                    .Select(f => new FeedbackNote(f.Reason!.Value, f.ExerciseTitle, Card(f.Cue, f.Solution), f.Count)));
                continue;
            }
            catch (PuglingApiException ex) when (ex.StatusCode is System.Net.HttpStatusCode.NotFound)
            {
                // Deleted since the unit was listed: nothing to learn from any more.
                continue;
            }

            var everyone = summary.ByCard
                .SelectMany(card => card.Reasons.Where(r => r.Reach == FeedbackReach.Everyone).Select(r => (card.ItemIndex, r)))
                .ToList();
            if (everyone.Count == 0) continue;
            var cards = await CardTextsAsync(exercise.Id, ct);
            notes.AddRange(everyone.Select(x => new FeedbackNote(x.r.Reason, exercise.Title,
                x.ItemIndex is { } index && cards.TryGetValue(index, out var card) ? card : null, x.r.Count)));
        }

        return new FeedbackFacts(notes);
    }

    /// <summary>
    /// The mistakes entered from the child's latest written class tests of the subject (B-4000), newest test first. Only with a
    /// child the content is tailored to: a general run must not carry one child's mistakes into the shared catalog, and only
    /// then may the agent read supervisor views. A child the account does not supervise (403) simply has none.
    /// </summary>
    private async Task<ClassTestFacts> LoadClassTestMistakesAsync(ChildFacts? dressedChild, int subjectId, CancellationToken ct)
    {
        if (dressedChild is null) return ClassTestFacts.None;
        try
        {
            var tests = (await supervisor.ListClassTestsAsync(dressedChild.ChildId, ct))
                .Where(t => t.SubjectId == subjectId && t.Status == KlassenarbeitStatus.Written)
                .OrderByDescending(t => t.ScheduledDate).ThenByDescending(t => t.Id)
                .Take(ClassTestFacts.MaxTests);
            var mistakes = new List<ClassTestMistake>();
            foreach (var test in tests)
            {
                var errors = await supervisor.ListClassTestErrorsAsync(test.Id, ClassTestFacts.MaxMistakes, ct);
                mistakes.AddRange(errors.Select(e => new ClassTestMistake(e.Art, e.Text, e.ExerciseTitle)));
            }
            return new ClassTestFacts(mistakes);
        }
        catch (PuglingApiException ex) when (ex.StatusCode is System.Net.HttpStatusCode.Forbidden or System.Net.HttpStatusCode.NotFound)
        {
            return ClassTestFacts.None;
        }
    }

    // "hello = hallo" where the solution is known, otherwise the prompt alone.
    private static string? Card(string? cue, string? solution) =>
        string.IsNullOrWhiteSpace(cue) ? null : string.IsNullOrWhiteSpace(solution) ? cue : $"{cue} = {solution}";

    /// <summary>
    /// The cards of an exercise as text, by the index feedback anchors them with: prompt and expected answer from the
    /// side-effect-free preview check (an empty answer sheet grades every card and discloses its solution). The prompt
    /// alone could name a card only by its translation, since the preview may ask a word list backwards. An exercise
    /// without gradable cards has no check (the server answers with an error); its reports then name the exercise.
    /// </summary>
    private async Task<IReadOnlyDictionary<int, string>> CardTextsAsync(int exerciseId, CancellationToken ct)
    {
        try
        {
            var result = await creator.CheckPreviewAsync(exerciseId, new PreviewCheckDto([]), ct);
            return result.Items.Where(i => !string.IsNullOrWhiteSpace(i.Prompt))
                .GroupBy(i => i.ItemIndex).ToDictionary(g => g.Key, g => Card(g.First().Prompt, g.First().Expected)!);
        }
        catch (PuglingApiException ex) when (ex.StatusCode is System.Net.HttpStatusCode.BadRequest
                                                 or System.Net.HttpStatusCode.NotFound)
        {
            return new Dictionary<int, string>();
        }
    }

    /// <summary>
    /// The word pairs of the target unit, taken from its vocabulary exercises in catalog order. Each word once: the
    /// first exercise that names it holds the book's translation, a later one at most a variant of it. Exercises the
    /// agent generated are left out - their pairs are a model's choice, and taking them as the word list would make
    /// the next run repeat them and pass a guessed translation off as the book's.
    /// <para>
    /// Also returns the exercises that make up the list: those adding at least one word. An exercise whose words all
    /// stand in an earlier one is a duplicate, and assigning it would make the child practice those words twice.
    /// </para>
    /// </summary>
    private async Task<(IReadOnlyList<VocabPair> Pool, IReadOnlyList<UnitWordList> Lists)> LoadUnitVocabularyAsync(
        GenerationRequest request, IReadOnlyList<ExerciseSummary> existing, CancellationToken ct)
    {
        var pairs = new List<VocabPair>();
        var lists = new List<UnitWordList>();
        // Folded like the server folds a word ("horse" = "the horse", B-336): two spellings of one word in a slice
        // would be a duplicate the model cannot repair, because the program fixed the words.
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var exercise in existing.Where(e => string.Equals(e.Type, "Vocabulary", StringComparison.OrdinalIgnoreCase)
                                                     && e.Description?.StartsWith(Drafting.DraftPrompts.GeneratedMarker,
                                                         StringComparison.Ordinal) != true))
        {
            var items = await creator.ListItemsAsync(request.SeriesId, request.SeriesUnitId, exercise.Id, ct);
            var fresh = items.OrderBy(i => i.OrderIndex)
                .Where(i => seen.Add(VocabKey.Part(i.Front)))
                .Select(i => new VocabPair(i.Front, i.Back, i.VocabularyId, i.Hint))
                .ToList();
            if (fresh.Count == 0) continue;
            pairs.AddRange(fresh);
            // The catalog's count is the cards the position plays - two per word for a list asked both ways (B-472).
            lists.Add(new UnitWordList(exercise.Id, exercise.Title, exercise.ItemCount ?? items.Count));
        }

        return (pairs, lists);
    }

    /// <summary>
    /// The interest tags the new exercise is <b>dressed</b> in (B-46). Two paths, and the briefing's child
    /// decides which one applies - not which switches were typed.
    /// <para>
    /// With a child: its <b>positively</b> weighted interests, and only those.
    /// <see cref="ChildFacts.WeightedInterests"/> is already filtered that way, which is the whole point -
    /// tagging an exercise with a dislike would label it with the very thing the prompt tells the model to
    /// avoid. The free-text interests carry no tag id and therefore cannot be tagged; only what came from
    /// the taxonomy can, and that is the same restriction the image selection lives with.
    /// </para>
    /// <para>
    /// Without a child: the slugs from <c>--interests</c>, resolved against the same taxonomy. Nothing is
    /// created here, so a typo cannot leave a dead tag behind - it aborts with the list of known slugs,
    /// because the silent alternative is an exercise that reports success and carries no dressing.
    /// </para>
    /// </summary>
    private async Task<IReadOnlyList<(int Id, string Label)>> ResolveInterestTagsAsync(
        GenerationRequest request, ChildFacts? child, CancellationToken ct)
    {
        if (child is not null)
        {
            // Both at once is not a merge but an unanswered question ("whose interests win?"), and B-46
            // decided two separate paths rather than a precedence. Saying so beats guessing.
            if (request.Interests.Count > 0)
                throw new AgentUsageException(
                    "--interests gilt für den kindlosen Pfad. Mit --child kommen die Interessen aus dem Kind selbst; "
                    + "nimm --general dazu, wenn du sie stattdessen vorgeben willst - dann entfällt allerdings die "
                    + "gesamte Zuschneidung auf das Kind (schwache Wörter, Name, Klassenstufe, Anrede), nicht nur "
                    + "die Einkleidung.");
            return [.. child.WeightedInterests.Select(i => (i.TagId, i.Label))];
        }

        if (request.Interests.Count == 0) return [];

        var tags = new List<(int Id, string Label)>();
        var unknown = new List<string>();
        foreach (var wanted in request.Interests)
        {
            var slug = wanted.Trim();
            // Asked for one at a time instead of listing the whole taxonomy: the list endpoint pages at
            // 100 by default and is ordered by slug, so a full listing would have silently reported every
            // tag past the hundredth as a typo - and offered a truncated "known slugs" list as proof
            // (found in the B-46 review).
            var treffer = await creator.ListInterestTagsAsync(search: slug, ct: ct);
            // `search` is a substring over slug OR label, so the exact comparison stays necessary.
            // Case-insensitive, because slugs are lower case by derivation (InterestSlug) - folding case
            // can only ever match what the caller read off the listing.
            var tag = treffer.FirstOrDefault(t => string.Equals(t.Slug, slug, StringComparison.OrdinalIgnoreCase));
            if (tag is not null) tags.Add((tag.Id, tag.Label));
            else unknown.Add(wanted);
        }

        if (unknown.Count > 0)
            throw new AgentUsageException(
                $"Unbekannte Interessen-Slugs: {string.Join(", ", unknown)}. "
                + "Die vorhandenen Stichwörter listet `pugling-creator` nicht selbst - sie stehen unter "
                + "GET api/v1/creator/interest-tags.");

        return tags;
    }

    /// <summary>
    /// The request's profile: the named one if it fits (<see cref="ProfileFit"/>, else a usage error), otherwise the
    /// best fit for the child among the profiles that fit the series and subject - the series' own first, then one
    /// without a series (B-484, B-488). One that wins on grade and school type but teaches another work would bring that
    /// work's persona to this one. Without either, it stays empty - the agent then works as a generalist, instead of
    /// aborting (a catalog without profiles must remain usable).
    /// </summary>
    public async Task<CreatorProfileResponse?> ResolveProfileAsync(GenerationRequest request, TextbookSeriesResponse series,
        SubjectResponse subject, CancellationToken ct = default)
    {
        if (request.ProfileId is int profileId)
        {
            CreatorProfileResponse named;
            try
            {
                named = await creator.GetProfileAsync(profileId, ct);
            }
            catch (PuglingApiException ex) when (ex.StatusCode is System.Net.HttpStatusCode.NotFound)
            {
                throw new AgentUsageException($"Creator-Profil {profileId} gibt es nicht – 'pugling-creator profiles' zeigt die vorhandenen.");
            }
            return ProfileFit.Problem(named, series, subject) is { } misfit ? throw new AgentUsageException(misfit) : named;
        }

        if (request.ChildId is not int childId) return null;

        // The same rule as for a named profile: only one that fits the work speaks; a teacher for every book of the
        // subject is the next best after the teacher of this one.
        var fitting = (await creator.MatchProfilesAsync(childId, request.SubjectId, ct))
            .Where(m => ProfileFit.Problem(m.Profile, series, subject) is null).ToList();
        return (fitting.FirstOrDefault(m => m.Profile.SeriesId == series.Id) ?? fitting.FirstOrDefault())?.Profile;
    }

    /// <summary>Condenses the profile into the prompt facts - the teacher, not the material.</summary>
    private static ProfileFacts Facts(CreatorProfileResponse profile) =>
        new(profile.Id, profile.Name, profile.SubjectName, profile.SchoolTypes, profile.GradeMin, profile.GradeMax,
            profile.SourceLang, profile.TargetLang, profile.Persona, profile.Didactics);

    /// <summary>
    /// The child with everything that drives the tailoring. A pure creator account sees no children; the
    /// exception points this out explicitly instead of passing through a bare 403.
    /// </summary>
    private async Task<ChildFacts> LoadChildAsync(int childId, CancellationToken ct)
    {
        ChildResponse child;
        try
        {
            child = await supervisor.GetChildAsync(childId, ct);
        }
        catch (PuglingApiException ex) when (ex.StatusCode is System.Net.HttpStatusCode.Forbidden
                                                 or System.Net.HttpStatusCode.NotFound)
        {
            throw new AgentUsageException(
                $"Kind {childId} ist für dieses Konto nicht sichtbar. Für eine individuelle Übung braucht der Agent " +
                $"ein Konto mit Creator-Rolle, das dieses Kind betreut (Supervisor). Prüfe Pugling:AccountId/Pugling:Pin – " +
                $"oder erzeuge mit --profile eine allgemeine Übung ohne Kind.");
        }

        var weighted = await LoadInterestsAsync(childId, ct);
        var textbooks = await LoadTextbooksAsync(childId, ct);

        return new ChildFacts(
            ChildId: child.Id,
            Name: child.Name,
            Age: child.BirthYear is { } year ? DateTime.UtcNow.Year - year : null,
            Grade: child.Grade,
            SchoolType: child.SchoolType,
            Gender: child.Gender,
            // Free text and weighted tags side by side: the free text carries nuances the taxonomy does not
            // know, the tags carry the ranking - and above all the dislikes.
            Interests: child.Interests,
            WeightedInterests: [.. weighted.Where(i => i.Weight > 0).OrderByDescending(i => i.Weight)],
            Dislikes: [.. weighted.Where(i => i.Weight < 0).OrderBy(i => i.Weight)],
            ProfileNotes: child.ProfileNotes,
            Textbooks: textbooks,
            // Filled in BuildAsync, once the exercise's language pair is known.
            WeakWords: []);
    }

    /// <summary>
    /// The weighted interests from the shared taxonomy. For the prompt, the <b>negative</b> ones matter
    /// most: a task about spiders is factually correct and still unusable if the child cannot stand
    /// spiders. If they are missing (freshly created child), the free text is all that remains.
    /// </summary>
    private async Task<IReadOnlyList<ChildInterestResponse>> LoadInterestsAsync(int childId, CancellationToken ct)
    {
        try
        {
            return await supervisor.ListInterestsAsync(childId, ct);
        }
        catch (PuglingApiException ex) when (ex.StatusCode is System.Net.HttpStatusCode.NotFound)
        {
            return [];
        }
    }

    private async Task<IReadOnlyList<TextbookResponse>> LoadTextbooksAsync(int childId, CancellationToken ct)
    {
        try
        {
            return await supervisor.ListTextbooksAsync(childId, ct);
        }
        catch (PuglingApiException ex) when (ex.StatusCode is System.Net.HttpStatusCode.NotFound)
        {
            // Generating works without a textbook too - then only the topic carries the subject matter.
            return [];
        }
    }
}
