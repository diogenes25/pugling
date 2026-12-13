using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Client;

namespace Pugling.Api.Tests;

/// <summary>
/// Drives <c>Pugling.Client</c> against the real API (in-process test server). This is the proof that the
/// shared HTTP layer holds up before the AI agents build on it: login/token, enum-as-string parity,
/// ProblemDetails→exception with a stable <c>code</c>, and the typed wrappers of both tiers.
/// </summary>
public class PuglingClientTests : IClassFixture<PuglingWebAppFactory>
{
    private readonly PuglingWebAppFactory _factory;

    public PuglingClientTests(PuglingWebAppFactory factory) => _factory = factory;

    // Seed: account 2 = Herr Schmidt (creator+supervisor, PIN 9999), account 1 = the father (PIN 0000, supervises child 1).
    private HttpClient Authenticated(int accountId, string pin) =>
        _factory.CreateDefaultClient(AuthHandler.Standalone(new PuglingClientOptions
        {
            BaseUrl = "http://localhost",
            AccountId = accountId,
            Pin = pin,
        }));

    private CreatorApi Creator() => new(Authenticated(2, "9999"));

    private SupervisorApi Supervisor() => new(Authenticated(1, "0000"));

    // The agent reads the student read views with the supervisor account (those controllers are only [Authorize]).
    private StudentApi ProgressOfChild() => new(Authenticated(1, "0000"));

    /// <summary>
    /// Without a token, <b>only</b> the login routes go out unauthenticated. The handler's filter used to
    /// match every path containing "/auth/" – including the <c>[Authorize]</c>-protected <c>auth/me</c>:
    /// that went out without a bearer token, and because the same shortcut skips the 401 retry, the caller
    /// inevitably got <c>unauthorized</c> instead of its identity.
    /// </summary>
    [Fact]
    public async Task Authentifizierte_Auth_Routen_bekommen_ihr_Token()
    {
        var creator = Creator();

        using var response = await creator.Http.GetAsync("api/v1/auth/me");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Client_meldet_sich_selbst_an_und_liest_das_Typ_Manifest()
    {
        var creator = Creator();

        // No manual token: the AuthHandler fetches it on the first call.
        var types = await creator.GetExerciseTypesAsync();

        Assert.NotEmpty(types);
        var vocabulary = Assert.Single(types, t => t.Type == "Vocabulary");
        Assert.Equal("vocabulary", vocabulary.AuthoringRoute);
        // Enum parity: the server sends "StudyPlanTest" as a string - without the converter that would break silently.
        Assert.Equal(ExerciseCheckMode.StudyPlanTest, vocabulary.CheckMode);
    }

    [Fact]
    public async Task Creator_legt_Fach_Reihe_Einheit_und_typisierte_Uebung_an()
    {
        var creator = Creator();

        var subject = await creator.CreateSubjectAsync(new CreateSubjectDto("Client-Test Englisch"));
        var series = await creator.CreateSeriesAsync(new CreateTextbookSeriesDto(
            "Client-Test Reihe", null, null, subject.Id, null, null, null, null));
        var unit = await creator.CreateUnitAsync(series.Id, new CreateSeriesUnitDto("Unit 1", null, 1, null, null, null, null));

        var payload = new ExercisePayload<VocabularyConfig>("Classroom words", 1, 10, new VocabularyConfig
        {
            Direction = "front-to-back",
            SourceLang = "en",
            TargetLang = "de",
            Items = [new VocabItem("the blackboard", "die Tafel"), new VocabItem("the break", "die Pause")],
        });
        var exercise = await creator.CreateExerciseAsync(series.Id, unit.Id, "vocabulary", payload);

        Assert.Equal("Vocabulary", exercise.Type);
        Assert.True(exercise.IsOwn);
        Assert.True(exercise.IsOwner);

        // The inline vocabulary must be materialized as its own item tier and linked in the store.
        var items = await creator.ListItemsAsync(series.Id, unit.Id, exercise.Id);
        Assert.Equal(2, items.Count);
        Assert.All(items, i => Assert.True(i.VocabularyId > 0));
        Assert.Contains(items, i => i.Front == "the blackboard" && i.Back == "die Tafel");

        // And the exercise has to be findable through the child-neutral catalog search.
        var found = await creator.SearchExercisesAsync(subjectId: subject.Id);
        Assert.Contains(found, e => e.Id == exercise.Id);
    }

    [Fact]
    public async Task Creator_dedupliziert_Vokabeln_ueber_Lookup()
    {
        var creator = Creator();

        var created = await creator.CreateVocabularyAsync(
            new CreateVocabularyDto(null, "en", "de", "lighthouse", "Leuchtturm", PartOfSpeech.Noun));

        var lookup = await creator.LookupVocabularyAsync(new LookupRequest("en", "de", ["lighthouse", "definitelynotaword"], null));

        var hit = Assert.Single(lookup.Words, w => w.Word == "lighthouse");
        Assert.True(hit.Exists);
        Assert.Contains(hit.Matches, m => m.Id == created.Id);
        Assert.False(Assert.Single(lookup.Words, w => w.Word == "definitelynotaword").Exists);
    }

    [Fact]
    public async Task Supervisor_baut_Plan_mit_Position_und_Lernziel()
    {
        var creator = Creator();
        var supervisor = Supervisor();

        // Create the content as the creator …
        var subject = await creator.CreateSubjectAsync(new CreateSubjectDto("Client-Test Steuerung"));
        var series = await creator.CreateSeriesAsync(new CreateTextbookSeriesDto(
            "Client-Test Steuerung Reihe", null, null, subject.Id, null, null, null, null));
        var unit = await creator.CreateUnitAsync(series.Id, new CreateSeriesUnitDto("Einheit 1", null, 1, null, null, null, null));
        var exercise = await creator.CreateExerciseAsync(series.Id, unit.Id, "matching",
            new ExercisePayload<MatchingConfig>("Verben zuordnen", 1, 8, new MatchingConfig
            {
                Instruction = "Match the infinitive with its past simple form.",
                Pairs = [new MatchPair("go", "went"), new MatchPair("buy", "bought")],
            }));

        // … and assign it as the supervisor.
        var child = Assert.Single(await supervisor.ListChildrenAsync(), c => c.Id == 1);
        var plan = await supervisor.CreatePlanAsync(
            new CreatePlanDto(child.Id, "Client-Test Plan", subject.Id, null, 14));
        var position = await supervisor.AddPositionAsync(plan.Id, new CreatePositionDto(
            ExerciseId: exercise.Id, Order: null, Stage: null, ItemCount: null, Scope: null,
            Cadence: GoalCadence.Daily, OrderStrategy: null, GoalThreshold: 2, RequireTypedTest: null,
            UseLeitner: null, MaxBox: null, BoxIntervalDays: null, StageSchedule: null,
            PointsGoalMet: 20, PenaltyCoins: 5, NewContentPoints: null, ComboThreshold: null,
            ComboBonusPoints: null, SpeedThresholdSeconds: null, SpeedBonusPoints: null));

        Assert.Equal(exercise.Id, position.ExerciseId);
        Assert.Equal(GoalCadence.Daily, position.Cadence);
        Assert.Equal(20, position.PointsGoalMet);
        Assert.Equal(5, position.PenaltyCoins);

        // The big goal including a milestone in ONE call - that was the condition for being able to replace the
        // former learn-goal tier without turning a one-sentence goal into two requests.
        var objective = await supervisor.CreateObjectiveAsync(child.Id, new CreateObjectiveRequest(
            "Vokabeln sitzen", null, ObjectiveKind.Committed, null, null, 0, 0,
            [new CreateKeyResultRequest(subject.Id, null, null, KeyResultMetric.MasteredPercent, 80, "80 % beherrschen")]));
        var etappe = Assert.Single(objective.KeyResults);
        Assert.Equal(80, etappe.TargetValue);
        Assert.Contains(await supervisor.ListObjectivesAsync(child.Id), o => o.Id == objective.Id);
    }

    [Fact]
    public async Task Supervisor_verschenkt_Muenzen_und_liest_das_Tagesdashboard()
    {
        var supervisor = Supervisor();

        var before = await supervisor.GetChildAsync(1);
        var entry = await supervisor.GrantPointsAsync(1, new PointsEntryDto(25, "Client-Test", Currency.Coins));
        var after = await supervisor.GetChildAsync(1);

        Assert.Equal(25, entry.Amount);
        Assert.Equal(PointKind.Manual, entry.Kind);
        Assert.Equal(before.Coins + 25, after.Coins);

        var dashboard = await supervisor.GetDailyOverviewAsync();
        Assert.Contains(dashboard.Children, c => c.ChildId == 1);
    }

    [Fact]
    public void Alle_Fassaden_lassen_sich_gemeinsam_registrieren()
    {
        // Regression: the HttpClientFactory rejects a shared AuthHandler instance on the second named client
        // ("InnerHandler must be null"). That is why only the token is shared.
        var services = new ServiceCollection();
        services.AddPuglingClient(options =>
        {
            options.BaseUrl = "http://localhost";
            options.AccountId = 1;
            options.Pin = "0000";
        });

        using var provider = services.BuildServiceProvider();

        Assert.NotNull(provider.GetRequiredService<CreatorApi>());
        Assert.NotNull(provider.GetRequiredService<SupervisorApi>());
        Assert.NotNull(provider.GetRequiredService<StudentApi>());
        Assert.Same(provider.GetRequiredService<PuglingTokenStore>(), provider.GetRequiredService<PuglingTokenStore>());
    }

    [Fact]
    public async Task Supervisor_pflegt_und_liest_die_Lehrbuecher_des_Kindes()
    {
        var supervisor = Supervisor();

        var created = await supervisor.CreateTextbookAsync(1,
            new CreateTextbookDto("Green Line 1", "Englisch", null, 5, "Klett", null, "Unit 3"));

        var books = await supervisor.ListTextbooksAsync(1);

        Assert.Contains(books, b => b.Id == created.Id && b.CurrentChapter == "Unit 3");
    }

    /// <summary>
    /// The path a Creator agent takes: create series and unit, set a profile on it, attach the series to
    /// the child's textbook – and then <b>find</b> the matching profile. The matching is the reason for
    /// the whole chain; without the series on the child it would be guesswork.
    /// </summary>
    [Fact]
    public async Task Creator_legt_Buchreihe_und_Profil_an_und_findet_es_zum_Kind()
    {
        var creator = Creator();
        var supervisor = Supervisor();

        var series = await creator.CreateSeriesAsync(new CreateTextbookSeriesDto(
            $"Access {Guid.NewGuid():N}", null, "Englisch", null,
            SchoolTypes.Gymnasium, "en", "de", null));
        var unit = await creator.CreateUnitAsync(series.Id, new CreateSeriesUnitDto(
            "Unit 3 – Growing up", 8, 3, null, ["Familie"], "Present perfect", "to grow up, responsibility"));

        // Grade and school type stay open: the seed child 1 should match this profile in any case. The ranking
        // itself is checked by CreatorProfileTests with a child created for the purpose.
        var profile = await creator.CreateProfileAsync(new CreateCreatorProfileDto(
            $"Englisch Access {Guid.NewGuid():N}", "Englisch", null, null,
            null, null, series.Id, "en", "de", "Du bist Englischlehrer.", "Kurze Sätze.", ["Vocabulary"], true));

        // Only the series on the child's textbook makes the match possible.
        var book = await supervisor.CreateTextbookAsync(1,
            new CreateTextbookDto("Access 8", "Englisch", null, 8, "Cornelsen", null, null, series.Id, unit.Id));
        Assert.Equal(unit.Label, book.CurrentUnitLabel);

        // The match endpoint reads child data: it needs the supervising account, not just the creator role.
        var supervisingCreator = new CreatorApi(Authenticated(1, "0000"));
        var matches = await supervisingCreator.MatchProfilesAsync(1);
        var match = Assert.Single(matches, m => m.Profile.Id == profile.Id);
        Assert.Contains("series_match", match.Reasons);

        // The same child with another account: the profile search is not a side channel onto child data.
        var foreign = await Assert.ThrowsAsync<PuglingApiException>(() => creator.MatchProfilesAsync(1));
        Assert.Equal(HttpStatusCode.NotFound, foreign.StatusCode);

        // The agent reads the units of the series before it invents subject matter.
        var units = await creator.ListUnitsAsync(series.Id, grade: 8);
        Assert.Contains(units, u => u.Grammar == "Present perfect");

        await creator.DeleteProfileAsync(profile.Id);
        await creator.DeleteSeriesAsync(series.Id);
    }

    [Fact]
    public async Task Supervisor_liest_den_Lernstand_seines_Kindes_ueber_die_Student_Sichten()
    {
        var progress = ProgressOfChild();

        // All three views must be open to the supervisor - the weakness analysis rests on them.
        var items = await progress.ListVocabularyProgressAsync(1, take: 5);
        var weakWords = await progress.ListWordMasteryAsync(1, onlyWeak: true, take: 5);
        var subjects = await progress.ListSubjectProgressAsync(1);

        Assert.NotNull(items);
        Assert.NotNull(weakWords);
        Assert.All(subjects, s => Assert.True(s.Progress.TotalItems >= 0));
    }

    [Fact]
    public async Task Fremdes_Kind_bleibt_auch_in_den_Student_Sichten_verschlossen()
    {
        // Herr Schmidt supervises no child - child 1's progress is none of their business.
        var foreign = new StudentApi(Authenticated(2, "9999"));

        var error = await Assert.ThrowsAsync<PuglingApiException>(() => foreign.ListWordMasteryAsync(1));

        Assert.Contains(error.StatusCode, new[] { HttpStatusCode.Forbidden, HttpStatusCode.NotFound });
    }

    [Fact]
    public async Task Fehler_werden_als_PuglingApiException_mit_stabilem_Code_geworfen()
    {
        var creator = Creator();

        // 404: there is no subject with this id.
        var notFound = await Assert.ThrowsAsync<PuglingApiException>(() => creator.GetSubjectAsync(999_999));
        Assert.Equal(HttpStatusCode.NotFound, notFound.StatusCode);
        Assert.False(string.IsNullOrWhiteSpace(notFound.Code));

        // 400 with field errors: Birkenbihl accepts no sentences without a decoding.
        var subject = await creator.CreateSubjectAsync(new CreateSubjectDto("Client-Test Fehler"));
        var series = await creator.CreateSeriesAsync(new CreateTextbookSeriesDto(
            "Client-Test Fehler Reihe", null, null, subject.Id, null, null, null, null));
        var unit = await creator.CreateUnitAsync(series.Id, new CreateSeriesUnitDto("Kapitel", null, 1, null, null, null, null));
        var invalid = await Assert.ThrowsAsync<PuglingApiException>(() =>
            creator.CreateExerciseAsync(series.Id, unit.Id, "birkenbihl",
                new ExercisePayload<BirkenbihlConfig>("Ohne Dekodierung", 1, 5, new BirkenbihlConfig
                {
                    LearningLang = "en",
                    NativeLang = "de",
                    Sentences = [new BirkenbihlSentence(0, "I go to school.", "Ich gehe zur Schule.", null!)],
                })));

        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.Equal("validation_error", invalid.Code);
        Assert.NotEmpty(invalid.Errors);
    }

    [Fact]
    public async Task Falsche_Rolle_liefert_403_statt_stiller_Fehlfunktion()
    {
        // Herr Schmidt is a pure teacher - they supervise no child and therefore must not read its points.
        var teacherAsSupervisor = new SupervisorApi(Authenticated(2, "9999"));

        var error = await Assert.ThrowsAsync<PuglingApiException>(() => teacherAsSupervisor.GetPointsAsync(1));

        Assert.Contains(error.StatusCode, new[] { HttpStatusCode.Forbidden, HttpStatusCode.NotFound });
        Assert.False(string.IsNullOrWhiteSpace(error.Code));
    }

    [Fact]
    public async Task Birkenbihl_wird_zweistufig_angelegt_und_serverseitig_dekodiert()
    {
        var creator = Creator();

        var subject = await creator.CreateSubjectAsync(new CreateSubjectDto("Client-Test Birkenbihl"));
        var series = await creator.CreateSeriesAsync(new CreateTextbookSeriesDto(
            "Client-Test Birkenbihl Reihe", null, null, subject.Id, null, null, null, null));
        var unit = await creator.CreateUnitAsync(series.Id, new CreateSeriesUnitDto("Kapitel", null, 1, null, null, null, null));
        var exercise = await creator.CreateExerciseAsync(series.Id, unit.Id, "birkenbihl",
            new ExercisePayload<BirkenbihlConfig>("At the school gate", 1, 15, new BirkenbihlConfig
            {
                LearningLang = "en",
                NativeLang = "de",
                Sentences = [],
            }));

        var sentence = await creator.AddBirkenbihlSentenceAsync(series.Id, unit.Id, exercise.Id,
            new BirkenbihlSentenceInput("I go to school every day.", "Ich gehe jeden Tag zur Schule."));

        Assert.Equal(1, sentence.SentenceId);
        Assert.NotEmpty(sentence.Result);
        // Word ids are unique across the exercise and are assigned server-side.
        Assert.Equal(sentence.Result.Select(w => w.WordId).Distinct().Count(), sentence.Result.Count);
        Assert.Contains(sentence.Result, w => w.LearningWord == "go");
    }

    /// <summary>
    /// The proof that the <b>shared</b> taxonomy holds up across tiers: the Creator tags an image, the
    /// Supervisor maintains the same interest on the child – and both land on the same tag. The later
    /// image selection builds exactly on this; two separate vocabularies could only guess.
    /// </summary>
    [Fact]
    public async Task Medien_und_Kind_Interessen_treffen_denselben_Tag()
    {
        var creator = Creator();
        var supervisor = Supervisor();

        var asset = await creator.CreateMediaAsync(new CreateMediaAssetDto(
            "Ein Astronaut schwebt vor der Erde",
            Rating: ContentRating.Everyone,
            Origin: MediaOrigin.Stock,
            Tags: ["Weltraum", "Foto"],
            Variants: [new CreateMediaVariantDto(MediaPurpose.Card, "https://cdn.test/astro-512.webp", 512, 512)]));

        // Enum parity in both directions (a string over the wire, an enum in the contract).
        Assert.Equal(ContentRating.Everyone, asset.Rating);
        Assert.Equal(MediaOrigin.Stock, asset.Origin);
        Assert.Equal(MediaPurpose.Card, Assert.Single(asset.Variants).Purpose);
        Assert.Contains("weltraum", asset.Tags);

        var interests = await supervisor.SetInterestsAsync(1, new SetChildInterestsDto(
            [new ChildInterestInput(3, Slug: "weltraum"), new ChildInterestInput(-2, Label: "Spinnen")]));

        var space = Assert.Single(interests, i => i.Slug == "weltraum");
        Assert.Equal(3, space.Weight);
        // A negative weight = a dislike; it excludes matching images hard later on.
        Assert.Equal(-2, Assert.Single(interests, i => i.Slug == "spinnen").Weight);

        // The same tag row now carries both sides - that is the pivot.
        var tag = Assert.Single(await creator.ListInterestTagsAsync("weltraum"));
        Assert.Equal(space.TagId, tag.Id);
        Assert.Equal(1, tag.MediaCount);
        Assert.Equal(1, tag.ChildCount);
    }

    /// <summary>
    /// The mapping is n:m in both directions – the reason for a dedicated resource instead of a column
    /// on the carrier. Here via the client: one motif gets two renderings, one of which also serves a
    /// second word.
    /// </summary>
    [Fact]
    public async Task Ein_Motiv_traegt_mehrere_Bilder_und_ein_Bild_dient_mehreren_Woertern()
    {
        var creator = Creator();

        var unicorn = await creator.CreateMediaAsync(new CreateMediaAssetDto(
            "Ein Einhorn laeuft im Comic-Stil", Key: "client_run_unicorn", Tags: ["Einhorn", "Comic"]));
        var flash = await creator.CreateMediaAsync(new CreateMediaAssetDto(
            "Flash rennt", Key: "client_run_flash", Tags: ["Superhelden"]));

        var en = await creator.CreateVocabularyAsync(new CreateVocabularyDto(null, "en", "de", "run", "laufen"));
        var de = await creator.CreateVocabularyAsync(new CreateVocabularyDto(null, "de", "en", "laufen", "run"));

        // One word, two renditions - the rank only decides on a tie of the interests.
        await creator.LinkVocabularyMediaAsync(en.Id, new AddMediaLinkDto(unicorn.Id, Weight: 5));
        await creator.LinkVocabularyMediaAsync(en.Id, new AddMediaLinkDto(Key: "client_run_flash"));
        // The same image on a second word (a separate store row per language direction).
        await creator.LinkVocabularyMediaAsync(de.Id, new AddMediaLinkDto(unicorn.Id));

        var forEnglish = await creator.ListVocabularyMediaAsync(en.Id);
        Assert.Equal(2, forEnglish.Count);
        Assert.Equal("client_run_unicorn", forEnglish[0].Asset.Key);

        var usage = await creator.GetMediaUsageAsync(unicorn.Id);
        Assert.Equal(2, usage.Count);
        Assert.All(usage, u => Assert.Equal("vocabulary", u.Carrier));

        // Deleting is not blocked: without an image the selection only shrinks, no placeholder remains.
        await creator.DeleteMediaAsync(flash.Id);
        Assert.Single(await creator.ListVocabularyMediaAsync(en.Id));
    }

    /// <summary>
    /// The upload via the client: an agent supplies bytes, the server produces the resolutions from
    /// them. Exactly the path an AI Creator later takes – it can generate images, but not host them.
    /// </summary>
    [Fact]
    public async Task Client_laedt_ein_Bild_hoch_und_der_Server_erzeugt_die_Aufloesungen()
    {
        var creator = Creator();

        var asset = await creator.UploadMediaAsync(TinyPng(600, 300), "generiert.png",
            // A keyword of its own: the tests of this class share a DB, and a neighboring test counts the
            // assets on "weltraum".
            "Ein generiertes Motiv", tags: ["Raumfahrt"], origin: MediaOrigin.Generated,
            source: "gpt-image-1-mini: a rocket; raumfahrt");

        Assert.Equal(MediaOrigin.Generated, asset.Origin);
        // B-485: the generator's trace survives the upload - without it nobody can tell which prompt drew the image.
        Assert.Equal("gpt-image-1-mini: a rocket; raumfahrt", asset.Source);
        Assert.Contains("raumfahrt", asset.Tags);
        // Thumb/card from one file; full stays at the source width (no upscaling).
        Assert.Equal(3, asset.Variants.Count);
        Assert.Equal(128, Assert.Single(asset.Variants, v => v.Purpose == MediaPurpose.Thumb).Width);
        Assert.Equal(600, Assert.Single(asset.Variants, v => v.Purpose == MediaPurpose.Full).Width);
        Assert.Matches("^#[0-9a-f]{6}$", asset.Placeholder!);
    }

    /// <summary>A real PNG – the server should work on decodable bytes, not on a dummy.</summary>
    private static byte[] TinyPng(int width, int height)
    {
        using var bitmap = new SkiaSharp.SKBitmap(width, height);
        using (var canvas = new SkiaSharp.SKCanvas(bitmap)) canvas.Clear(SkiaSharp.SKColors.SlateBlue);
        using var image = SkiaSharp.SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SkiaSharp.SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }

    /// <summary>The suitability filter hides what a child profile should never see.</summary>
    [Fact]
    public async Task MaxRating_blendet_nicht_freigegebene_Darstellungen_aus()
    {
        var creator = Creator();
        const string marker = "client-rating-motiv";

        await creator.CreateMediaAsync(new CreateMediaAssetDto($"{marker} kindgerecht"));
        await creator.CreateMediaAsync(new CreateMediaAssetDto($"{marker} erwachsen", Rating: ContentRating.Mature));

        Assert.Equal(2, (await creator.ListMediaAsync(marker)).Count);

        var kidSafe = Assert.Single(await creator.ListMediaAsync(marker, maxRating: ContentRating.Everyone));
        Assert.Equal(ContentRating.Everyone, kidSafe.Rating);
    }

    /// <summary>
    /// B-1156: the supervisor facade reads the learn level of its child - the same numbers the supervisor route serves as
    /// raw JSON. A route and mapping check, not a check of the calculation (that is <c>LernLevelTests</c>): red when the
    /// facade calls another route (the child's own <c>me/level</c> answers a supervisor with 403) or a field does not map.
    /// </summary>
    [Fact]
    public async Task Supervisor_liest_das_Lern_Level_seines_Kindes()
    {
        var level = await Supervisor().GetLearnLevelAsync(1);

        var raw = await (await TestApi.AdultAsync(_factory)).GetFromJsonAsync<JsonElement>("/api/v1/supervisor/children/1/level");
        Assert.Equal(raw.GetProperty("childId").GetInt32(), level.ChildId);
        Assert.Equal(raw.GetProperty("xp").GetInt32(), level.Xp);
        Assert.Equal(raw.GetProperty("level").GetInt32(), level.Level);
        Assert.Equal(raw.GetProperty("xpIntoLevel").GetInt32(), level.XpIntoLevel);
        Assert.Equal(raw.GetProperty("xpForNextLevel").GetInt32(), level.XpForNextLevel);
        Assert.Equal(raw.GetProperty("correctAnswers").GetInt32(), level.CorrectAnswers);
        Assert.Equal(raw.GetProperty("goalsMet").GetInt32(), level.GoalsMet);
        Assert.Equal(raw.GetProperty("testsPassed").GetInt32(), level.TestsPassed);
        Assert.Equal(raw.GetProperty("carriedXp").GetInt32(), level.CarriedXp);
    }
}
