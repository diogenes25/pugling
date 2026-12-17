using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>Shared helpers for the integration tests: login (father/child) and plan creation.</summary>
internal static class TestApi
{
    // Subject names are unique since the DB structure rebuild (the catalog is shared: "Englisch" may exist
    // only once). These helpers are called several times within the same test class - and thus against the
    // same DB; without names of their own the second call would collide with a 409. A counter instead of a
    // GUID, so that the names stay reproducible within one run.
    private static int _catalogSeq;

    /// <summary>A real, decodable PNG of one colour - a photo of an exercise book as far as the server can tell (B-761).</summary>
    public static byte[] PhotoPng(int width = 40, int height = 30)
    {
        using var bitmap = new SkiaSharp.SKBitmap(width, height);
        using (var canvas = new SkiaSharp.SKCanvas(bitmap)) canvas.Clear(SkiaSharp.SKColors.SteelBlue);
        using var image = SkiaSharp.SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SkiaSharp.SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }

    /// <summary>A homework hand-in form with <paramref name="count"/> photos under the field name <c>photos</c> (B-761).</summary>
    public static MultipartFormDataContent HomeworkPhotos(int count = 1, byte[]? content = null)
    {
        var form = new MultipartFormDataContent();
        for (var i = 0; i < count; i++)
        {
            var file = new ByteArrayContent(content ?? PhotoPng());
            file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
            form.Add(file, "photos", $"heft{i + 1}.png");
        }
        return form;
    }

    /// <summary>The child hands the homework in with one photo; the response as it came.</summary>
    public static Task<HttpResponseMessage> SubmitHomeworkAsync(HttpClient child, int homeworkId, int photos = 1) =>
        child.PostAsync($"/api/v1/student/homework/{homeworkId}/submissions", HomeworkPhotos(photos));

    /// <summary>A catalog name unique within the run – shared with tests that build their own exercise.</summary>
    public static string UniqueName(string prefix) =>
        $"{prefix} {Interlocked.Increment(ref _catalogSeq)}";

    private static async Task<string> TokenAsync(HttpClient c, string role, object dto)
    {
        var res = await c.PostAsJsonAsync($"/api/v1/auth/{role}", dto);
        res.EnsureSuccessStatusCode();
        return (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString()!;
    }

    /// <summary>Client with a father token (default: the seeded father, id 1 / PIN 0000).</summary>
    public static async Task<HttpClient> AdultAsync(WebApplicationFactory<Program> f, int id = 1, string pin = "0000")
    {
        var c = f.CreateClient();
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await TokenAsync(c, "adult", new { adultId = id, pin }));
        return c;
    }

    /// <summary>Client with a child token (default: the seeded child, id 1 / PIN 1111).</summary>
    public static async Task<HttpClient> ChildAsync(WebApplicationFactory<Program> f, int id = 1, string pin = "1111")
    {
        var c = f.CreateClient();
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await TokenAsync(c, "child", new { childId = id, pin }));
        return c;
    }

    /// <summary>
    /// Marks an existing adult as platform admin - deliberately only via the DB, as in real operation (there is
    /// no API path). <b>Flag before login:</b> the admin role claim is minted at login from <c>Adult.IsAdmin</c>,
    /// so a client whose token was issued earlier keeps seeing 403 (B-179). Prefer <see cref="AdminAdultAsync"/>
    /// unless the test needs a <i>particular</i> adult to become admin.
    /// </summary>
    public static void MakeAdmin(WebApplicationFactory<Program> f, int adultId)
    {
        using var scope = f.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        db.Adults.First(a => a.Id == adultId).IsAdmin = true;
        db.SaveChanges();
    }

    /// <summary>
    /// A <b>fresh</b> adult, flagged as admin, then logged in - in that order (see <see cref="MakeAdmin"/>).
    /// Fresh on purpose: flagging the seeded adult would leave the flag behind in the class-shared DB, and every
    /// later case of the same class in which the seeded adult himself is expected to get 403 would see the
    /// break-glass 200 instead and go red (measured while building B-178).
    /// </summary>
    public static async Task<HttpClient> AdminAdultAsync(WebApplicationFactory<Program> f, string pin)
    {
        var res = await f.CreateClient().PostAsJsonAsync("/api/v1/supervisor/adults",
            new { name = UniqueName("Admin"), pin });
        var id = await IdAsync(res);
        MakeAdmin(f, id);
        return await AdultAsync(f, id, pin);
    }

    /// <summary>Reads the <c>id</c> from a successful JSON response.</summary>
    public static Task<int> IdAsync(HttpResponseMessage res) => IdWithKeyAsync(res, "id");

    /// <summary>Reads an int property (e.g. <c>attemptId</c>) from a successful JSON response.</summary>
    public static async Task<int> IdWithKeyAsync(HttpResponseMessage res, string key)
    {
        res.EnsureSuccessStatusCode();
        return (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty(key).GetInt32();
    }

    /// <summary>
    /// Creates (as the supervisor) an <b>empty</b> study plan container and returns its id. Content is added
    /// via positions (<see cref="SeedLeitnerPosition"/>) - the plan itself carries none.
    /// </summary>
    public static async Task<int> CreateEmptyPlanAsync(HttpClient father, int childId = 1)
    {
        var res = await father.PostAsJsonAsync("/api/v1/supervisor/study-plans", new
        {
            childId,
            title = "Test-Plan",
            subjectId = await DefaultSubjectIdAsync(father),
            durationDays = 5,
        });
        return await IdAsync(res);
    }

    /// <summary>
    /// The seeded subject "Englisch" - the default subject of a test plan (B-539: a plan needs one). All plans made with
    /// it share one subject, so creating one switches off the child's previous plan exactly as before the rule became
    /// "one active plan per subject". Looked up by name: seeded ids depend on the seed's insert order.
    /// </summary>
    /// <param name="creator">A logged-in client with the creator role (reading subjects is creator-gated).</param>
    public static async Task<int> DefaultSubjectIdAsync(HttpClient creator)
    {
        var subjects = await creator.GetFromJsonAsync<JsonElement>("/api/v1/creator/subjects");
        return subjects.EnumerateArray().First(s => s.GetProperty("name").GetString() == "Englisch")
            .GetProperty("id").GetInt32();
    }

    /// <summary>Creates (as the creator) a textbook series with a subject and one unit and returns their ids.</summary>
    /// <param name="father">Logged-in creator/supervisor client.</param>
    /// <param name="subjectId">Subject the series is anchored to (a series without one can't host exercises).</param>
    /// <param name="unitLabel">Label of the single unit created for the series.</param>
    /// <param name="sourceLanguage">Learnt language of the series (native language then <c>de</c>); <c>null</c> = none.</param>
    public static async Task<(int seriesId, int seriesUnitId)> CreateSeriesAndUnitAsync(
        HttpClient father, int subjectId, string unitLabel = "Unit 1", string? sourceLanguage = null)
    {
        var seriesId = await IdAsync(await father.PostAsJsonAsync("/api/v1/creator/textbook-series", new
        {
            name = UniqueName("Reihe"),
            publisherId = (int?)null,
            subjectName = (string?)null,
            subjectId,
            schoolTypes = (object?)null,
            sourceLanguage,
            targetLanguage = sourceLanguage is null ? null : "de",
            notes = (string?)null,
        }));
        var seriesUnitId = await IdAsync(await father.PostAsJsonAsync($"/api/v1/creator/textbook-series/{seriesId}/units", new
        {
            label = unitLabel,
            grade = (int?)null,
            orderIndex = 1,
            topics = (string?)null,
            grammar = (string?)null,
            vocabularyNotes = (string?)null,
        }));
        return (seriesId, seriesUnitId);
    }

    /// <summary>Creates (as the supervisor) subject → series/unit → an arithmetic exercise and returns their ids.</summary>
    /// <param name="father">Logged-in creator/supervisor client.</param>
    /// <param name="problems">
    /// Problems for the exercise; empty = the one default problem "7 × 6". Multiple are needed as soon as a
    /// hit rate between 0% and 100% needs to be tested.
    /// </param>
    public static async Task<(int subjectId, int seriesUnitId, int exerciseId)> CreateArithmeticExerciseAsync(
        HttpClient father, params (string Prompt, int Answer)[] problems)
    {
        var tasks = problems.Length > 0 ? problems : [("7 × 6", 42)];
        var subjectId = await IdAsync(await father.PostAsJsonAsync("/api/v1/creator/subjects", new { name = UniqueName("Katalog-Test") }));
        var (seriesId, seriesUnitId) = await CreateSeriesAndUnitAsync(father, subjectId, "Kapitel 1");
        var exerciseId = await IdAsync(await father.PostAsJsonAsync(
            $"/api/v1/creator/textbook-series/{seriesId}/units/{seriesUnitId}/arithmetic", new
            {
                title = "Kleines 1×1",
                orderIndex = 1,
                rewardPoints = 10,
                config = new { problems = tasks.Select(t => new { prompt = t.Prompt, answer = t.Answer, tolerance = 0 }) },
            }));
        return (subjectId, seriesUnitId, exerciseId);
    }

    /// <summary>
    /// Five words - exactly <see cref="VocabularyLimits.MinWords"/> - for a fixture that is assigned through the API, which
    /// keeps the lower bound on assigning (B-596) since B-1454. Starts with the two words of the default fixture.
    /// </summary>
    public static readonly (string Front, string Back)[] AssignableVocab =
        [("hello", "hallo"), ("goodbye", "tschüss"), ("thanks", "danke"), ("please", "bitte"), ("friend", "Freund")];

    /// <summary>
    /// Creates (as the supervisor) a vocabulary exercise in the catalog and returns its id. Without named words it holds two
    /// (hello, goodbye) - below the lower bound on assigning: enough for a position seeded in the database, not for one
    /// assigned through the API (pass <see cref="AssignableVocab"/> there).
    /// </summary>
    public static Task<int> CreateVocabExerciseAsync(HttpClient father, params (string Front, string Back)[] items) =>
        CreateVocabExerciseAsync(father, "en", "de", items);

    /// <summary>Like the overload above (en → de), but for an explicit language pair.</summary>
    public static async Task<int> CreateVocabExerciseAsync(HttpClient father, string sourceLang, string targetLang,
        params (string Front, string Back)[] items)
    {
        var vocab = items.Length > 0 ? items : [("hello", "hallo"), ("goodbye", "tschüss")];
        var subjectId = await IdAsync(await father.PostAsJsonAsync("/api/v1/creator/subjects", new { name = UniqueName("Englisch-Pos") }));
        var (seriesId, seriesUnitId) = await CreateSeriesAndUnitAsync(father, subjectId);
        return await IdAsync(await father.PostAsJsonAsync(
            $"/api/v1/creator/textbook-series/{seriesId}/units/{seriesUnitId}/vocabulary", new
            {
                title = "Begrüßungen",
                orderIndex = 1,
                rewardPoints = 10,
                config = new { direction = "front-to-back", sourceLang, targetLang, items = vocab.Select(i => new { front = i.Front, back = i.Back }) },
            }));
    }

    /// <summary>
    /// Like <c>CreateVocabExerciseAsync</c>, for a pool above
    /// <see cref="VocabularyLimits.MaxWords"/> words (B-596): the creator routes refuse to grow an exercise past ten, so the
    /// first ten go over the route and the rest is written by the item service - the shape of the long word lists the real
    /// books left before the rule. For tests whose subject is a big pool (dose, level over 200 words), not the authoring rule.
    /// </summary>
    public static async Task<int> CreateLongVocabExerciseAsync(WebApplicationFactory<Program> f, HttpClient father,
        string sourceLang, string targetLang, params (string Front, string Back)[] items)
    {
        var id = await CreateVocabExerciseAsync(father, sourceLang, targetLang, [.. items.Take(VocabularyLimits.MaxWords)]);
        await AppendVocabItemsAsync(f, id, sourceLang, targetLang, [.. items.Skip(VocabularyLimits.MaxWords)]);
        return id;
    }

    /// <summary>
    /// Appends words to an existing vocabulary exercise past the creator routes (they refuse growth above ten words, B-596),
    /// through the item service the way the long lists of the real books came to be. Test setup only.
    /// </summary>
    public static async Task AppendVocabItemsAsync(WebApplicationFactory<Program> f, int exerciseId, string sourceLang,
        string targetLang, params (string Front, string Back)[] items)
    {
        if (items.Length == 0) return;
        using var scope = f.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        var added = await scope.ServiceProvider.GetRequiredService<Services.Creator.VocabularyStoreService>()
            .GetOrCreateManyAsync(sourceLang, targetLang, [.. items.Select(i => (i.Front, i.Back))]);
        await db.SaveChangesAsync();
        var current = await db.ExerciseItems.Where(i => i.ExerciseId == exerciseId).OrderBy(i => i.OrderIndex)
            .Select(i => i.VocabularyId).ToListAsync();
        await scope.ServiceProvider.GetRequiredService<Services.Creator.ExerciseItemService>()
            .ReconcileAsync(exerciseId, [.. current.Concat(added.Select(v => v.Id)).Select(v => new Services.Creator.DesiredItem(v, null))]);
    }

    /// <summary>
    /// Creates (as the supervisor) a family shop article together with a listing (<c>ShopListing</c>) and
    /// returns the listing id. Shared setup helper for the shop tests (instead of posting article+listing by
    /// hand in every test). The article number is unique per father - it may repeat across multiple fathers.
    /// </summary>
    public static async Task<int> CreateShopListingAsync(HttpClient supervisor, string articleNumber,
        int coinPrice, int unitsPerPurchase, int stock, string articleTitle = "Test-Artikel",
        string listingTitle = "", int gemPrice = 0, string unitType = "Stueck", string actionType = "Sonstiges")
    {
        var articleId = await IdAsync(await supervisor.PostAsJsonAsync("/api/v1/supervisor/shop/articles",
            new { articleNumber, title = articleTitle, unitType, actionType }));
        return await IdAsync(await supervisor.PostAsJsonAsync($"/api/v1/supervisor/shop/articles/{articleId}/listings",
            new { title = listingTitle, coinPrice, gemPrice, unitsPerPurchase, maxStock = stock }));
    }

    /// <summary>
    /// Creates (as the supervisor) a store vocabulary entry "simply" (auto key) and returns (id, key).
    /// <paramref name="translationAlternatives"/> declares further equally valid translations.
    /// </summary>
    public static async Task<(int id, string key)> CreateStoreVocabAsync(HttpClient father, string word, string translation,
        string src = "en", string tgt = "de", string[]? translationAlternatives = null)
    {
        var res = await father.PostAsJsonAsync("/api/v1/creator/vocabulary",
            new { sourceLanguage = src, targetLanguage = tgt, word, translation, translationAlternatives });
        res.EnsureSuccessStatusCode();
        var v = await res.Content.ReadFromJsonAsync<JsonElement>();
        return (v.GetProperty("id").GetInt32(), v.GetProperty("key").GetString()!);
    }

    /// <summary>
    /// The keys plus unique filler entries from the store up to <see cref="VocabularyLimits.MinWords"/>, for a reference
    /// exercise that is assigned through the API (lower bound on assigning, B-596). The named keys keep their indexes.
    /// </summary>
    public static async Task<string[]> AssignableKeysAsync(HttpClient father, params string[] keys)
    {
        var marker = Guid.NewGuid().ToString("N")[..6];
        var all = new List<string>(keys);
        for (var i = keys.Length + 1; i <= VocabularyLimits.MinWords; i++)
            all.Add((await CreateStoreVocabAsync(father, $"filler{i}-{marker}", $"Füllwort{i}-{marker}")).key);
        return [.. all];
    }

    /// <summary>Resolves a store key to its id (refs now reference by id).</summary>
    public static async Task<int> ResolveVocabIdAsync(HttpClient father, string key)
    {
        var list = await father.GetFromJsonAsync<List<JsonElement>>(
            $"/api/v1/creator/vocabulary?search={Uri.EscapeDataString(key)}&take=500");
        return list!.First(v => v.GetProperty("key").GetString() == key).GetProperty("id").GetInt32();
    }

    /// <summary>
    /// Gifts a child <paramref name="coins"/> coins as the supervisor, in entries of at most 1000 (B-1302: one manual
    /// entry is capped, so a fixture that needs more books several, like a father would).
    /// </summary>
    public static async Task GiftCoinsAsync(HttpClient father, int childId, int coins, string reason = "Test")
    {
        for (var left = coins; left > 0; left -= 1000)
            (await father.PostAsJsonAsync($"/api/v1/supervisor/children/{childId}/points",
                new { amount = Math.Min(left, 1000), reason })).EnsureSuccessStatusCode();
    }

    /// <summary>Creates (as the supervisor) a vocabulary exercise that references store entries by id; returns its id.</summary>
    public static Task<int> CreateVocabRefExerciseAsync(HttpClient father, params string[] keys) =>
        CreateVocabRefExerciseAsync(father, 10, keys);

    /// <summary>
    /// As above, but with an explicit points recommendation. An overload rather than a second helper: the
    /// recommendation is the only thing B-45 varies, and a copy of the series/unit setup would be a third
    /// version of the same fixture.
    /// </summary>
    public static async Task<int> CreateVocabRefExerciseAsync(HttpClient father, int rewardPoints, params string[] keys)
    {
        var ids = new List<int>();
        foreach (var key in keys) ids.Add(await ResolveVocabIdAsync(father, key));

        var subjectId = await IdAsync(await father.PostAsJsonAsync("/api/v1/creator/subjects", new { name = UniqueName("Englisch-Ref") }));
        var (seriesId, seriesUnitId) = await CreateSeriesAndUnitAsync(father, subjectId);
        return await IdAsync(await father.PostAsJsonAsync(
            $"/api/v1/creator/textbook-series/{seriesId}/units/{seriesUnitId}/vocabulary", new
            {
                title = "Vokabeln (Store)",
                orderIndex = 1,
                rewardPoints,
                config = new { direction = "front-to-back", refs = ids.Select(id => new { vocabularyId = id }) },
            }));
    }

    /// <summary>Books one ledger entry for a child at a fixed instant, straight into the database: the API only books "now".</summary>
    public static void Book(WebApplicationFactory<Program> f, int childId, int amount, PointKind kind, DateTime at)
    {
        using var scope = f.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        db.ChildPointsEntries.Add(new ChildPointsEntry { ChildId = childId, Amount = amount, Kind = kind, Reason = "Test", CreatedAt = at });
        db.SaveChanges();
    }

    /// <summary>
    /// Seeds a plan container directly with one (Leitner) position on the exercise. With
    /// <paramref name="introduced"/> (default) every atom counts as already shown, so the cards come at the stage
    /// under test - without it a vocabulary card's first contact is an introduction (B-419). Pass <c>false</c>
    /// to test that first contact.
    /// </summary>
    public static (int planId, int positionId) SeedLeitnerPosition(WebApplicationFactory<Program> f, int exerciseId,
        int stage, int childId = 1, GoalCadence cadence = GoalCadence.Daily, int? goalThreshold = null,
        bool useLeitner = true, bool requireTypedTest = false, int pointsGoalMet = 20,
        int comboThreshold = 5, int comboBonusPoints = 5, int speedThresholdSeconds = 0, int speedBonusPoints = 0,
        PracticeOrder orderStrategy = PracticeOrder.WeakestFirst, List<ScoringTimeSlot>? timeSlots = null,
        bool introduced = true)
    {
        var ids = SeedLeitnerPositionCore(f, exerciseId, stage, childId, cadence, goalThreshold, useLeitner,
            requireTypedTest, pointsGoalMet, comboThreshold, comboBonusPoints, speedThresholdSeconds, speedBonusPoints,
            orderStrategy, timeSlots);
        if (introduced) MarkIntroduced(f, ids.positionId);
        return ids;
    }

    /// <summary>
    /// Marks every atom of the position as introduced the day before (B-419), as if the child had seen it in an
    /// earlier round, and - unless <paramref name="climbed"/> is off - as past the vocabulary ladder (B-476): box
    /// <see cref="ClimbedBox"/>, the first box asked at the position's own stage. Review count and due date stay
    /// untouched, so the first graded review still counts as new content - the test plays a known word at its stage
    /// instead of an introduction card or a lower rung.
    /// </summary>
    public static void MarkIntroduced(WebApplicationFactory<Program> f, int positionId, bool climbed = true)
    {
        using var scope = f.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        var play = scope.ServiceProvider.GetRequiredService<PositionPlayService>();
        var pos = db.PlanPositions.Include(p => p.Exercise).Include(p => p.StudyPlan).Single(p => p.Id == positionId);
        // Only content that introduces its cards has a first contact to skip; the rest keeps no progress here. Asked per card:
        // an arithmetic problem is introduced only with a worked solution (B-1551).
        if (play.TypeOf(pos.Exercise!) is not { } type) return;
        var today = scope.ServiceProvider.GetRequiredService<LearningDay>().Today;
        var items = play.ItemsOfAsync(pos, today, pos.StudyPlan!.ChildId, CancellationToken.None).GetAwaiter().GetResult();
        if (!items.Any(i => type.IntroductionStageFor(i) is not null)) return;
        var count = items.Count;
        var yesterday = DateOnly.FromDateTime(scope.ServiceProvider.GetRequiredService<TimeProvider>().GetUtcNow().UtcDateTime).AddDays(-1);
        var existing = db.PositionItemProgress.Where(p => p.PlanPositionId == positionId).ToDictionary(p => p.ItemIndex);
        for (var i = 0; i < count; i++)
        {
            if (!existing.TryGetValue(i, out var prog))
                db.PositionItemProgress.Add(prog = new PositionItemProgress { PlanPositionId = positionId, ExerciseId = TestApi.ExerciseOf(db, positionId), ItemIndex = i });
            prog.IntroducedAt ??= yesterday;
            // B-643: a word seen in an earlier round counts as known only once imprinted - as the migration's backfill does.
            prog.ImprintedAt ??= prog.IntroducedAt;
            if (climbed) prog.Box = Math.Max(prog.Box, ClimbedBox);
        }
        db.SaveChanges();
    }

    /// <summary>
    /// The exercise a seeded progress row belongs to (B-848): the position's own one - a test that seeds rows plays no
    /// build path unless it says so.
    /// </summary>
    public static int ExerciseOf(PuglingDbContext db, int positionId) =>
        db.PlanPositions.Where(p => p.Id == positionId).Select(p => p.ExerciseId).Single();

    /// <summary>The first Leitner box at which a vocabulary card is asked at its position's own stage (B-476).</summary>
    public const int ClimbedBox = 3;

    private static (int planId, int positionId) SeedLeitnerPositionCore(WebApplicationFactory<Program> f, int exerciseId,
        int stage, int childId, GoalCadence cadence, int? goalThreshold, bool useLeitner, bool requireTypedTest,
        int pointsGoalMet, int comboThreshold, int comboBonusPoints, int speedThresholdSeconds, int speedBonusPoints,
        PracticeOrder orderStrategy, List<ScoringTimeSlot>? timeSlots)
    {
        using var scope = f.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        // The server's clock, not the wall's: plan dates and the position's CreatedAt feed day logic (B-476 ladder
        // deadline) that runs on the TimeProvider, and a test that froze or advanced it must see one calendar.
        var now = scope.ServiceProvider.GetRequiredService<TimeProvider>().GetUtcNow().UtcDateTime;
        var today = DateOnly.FromDateTime(now);
        // The default subject of a test plan (see DefaultSubjectIdAsync): a seeded plan is one the API could have made.
        var subjectId = db.Subjects.Where(s => s.Name == "Englisch").Select(s => (int?)s.Id).FirstOrDefault();
        var plan = new StudyPlan
        {
            ChildId = childId,
            Title = "Positions-Plan",
            SubjectId = subjectId,
            StartDate = today,
            EndDate = today.AddDays(5),
        };
        var pos = new PlanPosition
        {
            CreatedAt = now,
            ExerciseId = exerciseId,
            Order = 0,
            Stage = stage,
            Cadence = cadence,
            GoalThreshold = goalThreshold,
            UseLeitner = useLeitner,
            RequireTypedTest = requireTypedTest,
            NewContentPoints = 10,
            PointsGoalMet = pointsGoalMet,
            ComboThreshold = comboThreshold,
            ComboBonusPoints = comboBonusPoints,
            SpeedThresholdSeconds = speedThresholdSeconds,
            SpeedBonusPoints = speedBonusPoints,
            OrderStrategy = orderStrategy,
            TimeSlots = timeSlots,
        };
        plan.Positions.Add(pos);
        db.StudyPlans.Add(plan);
        db.SaveChanges();
        return (plan.Id, pos.Id);
    }

    /// <summary>Base URL of the position practice sessions.</summary>
    public static string PracticeBase(int planId, int positionId) =>
        $"/api/v1/student/study-plans/{planId}/positions/{positionId}/practice-sessions";

    /// <summary>Starts a position practice session and returns its id.</summary>
    public static async Task<int> StartPositionSessionAsync(HttpClient child, int planId, int positionId) =>
        await IdAsync(await child.PostAsJsonAsync(PracticeBase(planId, positionId), new { }));

    /// <summary>Reviews a card server-side (typed via <paramref name="givenAnswer"/>, otherwise self-assessment).</summary>
    public static Task<HttpResponseMessage> PositionReviewAsync(HttpClient child, int planId, int positionId, int sessionId,
        int itemIndex, string? givenAnswer = null, bool? wasKnown = null) =>
        child.PostAsJsonAsync($"{PracticeBase(planId, positionId)}/{sessionId}/review",
            new { itemIndex, givenAnswer, wasKnown });

    /// <summary>
    /// Moves the start of a practice round back by <paramref name="seconds"/>. The heartbeat credits at most the wall-clock time
    /// since the round began (B-5212), so a test that credits time with one beat must first let that time pass.
    /// </summary>
    public static void BackdateSession(WebApplicationFactory<Program> f, int sessionId, int seconds)
    {
        using var scope = f.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        var session = db.PracticeSessions.Single(s => s.Id == sessionId);
        session.StartedAt = session.StartedAt.AddSeconds(-seconds);
        // The child's last credited beat (B-5212) bounds the next one as well; "this much time passed" moves it along.
        var child = db.Children.Single(c => c.Id == db.StudyPlans.Single(p => p.Id == session.StudyPlanId).ChildId);
        if (child.LastPracticeBeatAt is { } beat) child.LastPracticeBeatAt = beat.AddSeconds(-seconds);
        db.SaveChanges();
    }
}
