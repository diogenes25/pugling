using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// B-586: the supervisor answers a child's feedback with a short text, and the child reads it with the done notice - but not
/// while it has a test of that exercise running, where the text would be a way to the solution the solution-field rule does
/// not see. Every case runs on its own child; each names the change that turns it red.
/// </summary>
public class FeedbackReplyTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    private sealed record Kid(HttpClient Father, HttpClient Child, int ChildId, int ExerciseId, int PlanId, int PositionId)
    {
        public string FeedbackUrl => $"/api/v1/student/study-plans/{PlanId}/positions/{PositionId}/feedback";
        public string NoticesUrl => $"/api/v1/student/children/{ChildId}/feedback-notices";
        public string TestsUrl => $"/api/v1/student/study-plans/{PlanId}/positions/{PositionId}/tests";
    }

    // Own child of the seeded father with one vocabulary position (hello/goodbye, typed).
    private async Task<Kid> KidAsync()
    {
        var father = await TestApi.AdultAsync(factory);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Frager"), pin = "4712" }));
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father);
        var (planId, positionId) = TestApi.SeedLeitnerPosition(factory, exerciseId, (int)TestStage.FreeText, childId: childId);
        return new Kid(father, await TestApi.ChildAsync(factory, childId, "4712"), childId, exerciseId, planId, positionId);
    }

    private static async Task<JsonElement> OkJsonAsync(HttpResponseMessage res)
    {
        Assert.True(res.IsSuccessStatusCode, $"{(int)res.StatusCode}: {await res.Content.ReadAsStringAsync()}");
        return await res.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static async Task AssertProblemAsync(HttpResponseMessage res, HttpStatusCode status, string code)
    {
        Assert.Equal(status, res.StatusCode);
        Assert.Equal(code, (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
    }

    private T WithDb<T>(Func<PuglingDbContext, T> body)
    {
        using var scope = factory.Services.CreateScope();
        return body(scope.ServiceProvider.GetRequiredService<PuglingDbContext>());
    }

    private DateOnly Today()
    {
        using var scope = factory.Services.CreateScope();
        return scope.ServiceProvider.GetRequiredService<LearningDay>().Today;
    }

    private ExerciseFeedback Row(int id) => WithDb(db => db.ExerciseFeedbacks.AsNoTracking().Single(f => f.Id == id));

    // A text-only question about card 0 - the "question" of the story is a report with a text only (decision 1).
    private static async Task<int> AskAsync(Kid k, string text = "Warum ist das falsch?") =>
        (await OkJsonAsync(await k.Child.PostAsJsonAsync(k.FeedbackUrl, new { text, itemIndex = 0 })))
            .GetProperty("ids")[0].GetInt32();

    private static Task<HttpResponseMessage> ReplyAsync(HttpClient supervisor, int id, string? replyText, string status = "Done") =>
        supervisor.PatchAsJsonAsync($"/api/v1/supervisor/feedback/{id}", new { status, replyText });

    private static async Task<JsonElement> NoticeAsync(HttpClient client, Kid k, int id) =>
        (await OkJsonAsync(await client.GetAsync(k.NoticesUrl))).EnumerateArray()
            .Single(n => n.GetProperty("id").GetInt32() == id);

    private static string? ReplyOf(JsonElement e) => e.GetProperty("replyText").GetString();

    // Acknowledges the notice the way the app does: echoing the answer it was shown.
    private static async Task<HttpResponseMessage> SeenAsync(Kid k, int id)
    {
        var shown = (await NoticeAsync(k.Child, k, id)).GetProperty("repliedAt").GetString();
        var query = shown is null ? "" : $"?repliedAt={Uri.EscapeDataString(shown)}";
        return await k.Child.PostAsync($"{k.NoticesUrl}/{id}/seen{query}", null);
    }

    // Another supervisor of the kid (own account, linked as mother).
    private async Task<HttpClient> MotherAsync(Kid k)
    {
        var id = await TestApi.IdAsync(await factory.CreateClient().PostAsJsonAsync("/api/v1/supervisor/adults",
            new { name = TestApi.UniqueName("Mutter"), pin = "2424" }));
        (await k.Father.PostAsJsonAsync($"/api/v1/supervisor/children/{k.ChildId}/supervisors",
            new { supervisorId = id, relation = "Mother" })).EnsureSuccessStatusCode();
        return await TestApi.AdultAsync(factory, id, "2424");
    }

    /// <summary>
    /// AK 1: done with an answer - the supervisor's list shows it trimmed, with author and time, and the child's notice
    /// carries the text while no test runs. Red if <c>FeedbackNotice</c>/<c>NoticesAsync</c> does not carry the text, or the
    /// list does not show it.
    /// </summary>
    [Fact]
    public async Task Antwort_erreicht_das_Kind_ohne_laufenden_Test()
    {
        var k = await KidAsync();
        var id = await AskAsync(k);

        var entry = await OkJsonAsync(await ReplyAsync(k.Father, id, "  Achte auf das zweite l.  "));

        Assert.Equal("Achte auf das zweite l.", ReplyOf(entry));
        Assert.Equal(JsonValueKind.String, entry.GetProperty("repliedAt").ValueKind);
        Assert.False(string.IsNullOrEmpty(entry.GetProperty("repliedByName").GetString()));
        var notice = await NoticeAsync(k.Child, k, id);
        Assert.Equal(("Achte auf das zweite l.", false), (ReplyOf(notice), notice.GetProperty("replyWaiting").GetBoolean()));
    }

    /// <summary>
    /// AK 2: done without an answer gives the child <c>replyText = null</c>; a blank answer and an answer with open are
    /// <c>validation_error</c> and store nothing. Red if a blank text counts as an answer or an answer is taken without done.
    /// </summary>
    [Fact]
    public async Task Ohne_Antwort_leer_und_offen_werden_nicht_zur_Antwort()
    {
        var k = await KidAsync();
        var id = await AskAsync(k);

        await AssertProblemAsync(await ReplyAsync(k.Father, id, "   "), HttpStatusCode.BadRequest, "validation_error");
        await AssertProblemAsync(await ReplyAsync(k.Father, id, "Lies nochmal", "Open"), HttpStatusCode.BadRequest,
            "validation_error");
        Assert.Equal((FeedbackStatus.Open, (string?)null), (Row(id).Status, Row(id).ReplyText));

        await OkJsonAsync(await ReplyAsync(k.Father, id, null));
        var notice = await NoticeAsync(k.Child, k, id);
        Assert.Equal(JsonValueKind.Null, notice.GetProperty("replyText").ValueKind);
        Assert.False(notice.GetProperty("replyWaiting").GetBoolean());
    }

    /// <summary>AK 3: 500 characters are taken, 501 are <c>validation_error</c>. Red if the bound is missing or off by one.</summary>
    [Fact]
    public async Task Antwort_hat_dieselbe_Grenze_wie_die_Meldung()
    {
        var k = await KidAsync();
        var id = await AskAsync(k);

        await AssertProblemAsync(await ReplyAsync(k.Father, id, new string('a', 501)), HttpStatusCode.BadRequest,
            "validation_error");
        Assert.Null(Row(id).ReplyText);
        await OkJsonAsync(await ReplyAsync(k.Father, id, new string('a', 500)));
        Assert.Equal(500, Row(id).ReplyText!.Length);
    }

    /// <summary>
    /// AK 4: a supervisor of other children answers like an unknown id - 404, nothing stored. Red if the ownership check is
    /// missing on the answer path.
    /// </summary>
    [Fact]
    public async Task Fremder_Betreuer_bekommt_404()
    {
        var k = await KidAsync();
        var id = await AskAsync(k);
        var strangerId = await TestApi.IdAsync(await factory.CreateClient().PostAsJsonAsync("/api/v1/supervisor/adults",
            new { name = TestApi.UniqueName("Fremd"), pin = "3535" }));
        var stranger = await TestApi.AdultAsync(factory, strangerId, "3535");

        await AssertProblemAsync(await ReplyAsync(stranger, id, "Hallo"), HttpStatusCode.NotFound, "not_found");
        Assert.Equal((FeedbackStatus.Open, (string?)null), (Row(id).Status, Row(id).ReplyText));
    }

    // An open attempt of the child's own (not a supervisor's) on the given position, started today.
    private int SeedOpenAttempt(int planId, int positionId, DateOnly day) => WithDb(db =>
    {
        var attempt = new TestAttempt
        {
            StudyPlanId = planId,
            PlanPositionId = positionId,
            Day = day,
            StageValue = (int)TestStage.FreeText,
            Graded = true,
            StartedAt = DateTime.UtcNow,
            TotalItems = 2,
            Order = [0, 1],
        };
        db.TestAttempts.Add(attempt);
        db.SaveChanges();
        return attempt.Id;
    });

    /// <summary>
    /// AK 5: a running test of the child on a SECOND position of the same exercise holds the answer back - for the child and
    /// for the supervisor reading along (risk 2) - and the notice cannot be acknowledged meanwhile (it would swallow the
    /// answer); once the test is submitted the text is there and "seen" works. Red if the lock sits only on writing, on the
    /// reported position instead of the exercise, or not on the acknowledgement.
    /// </summary>
    [Fact]
    public async Task Antwort_wartet_bis_der_Test_derselben_Uebung_abgegeben_ist()
    {
        var k = await KidAsync();
        var id = await AskAsync(k);
        var (plan2, position2) = TestApi.SeedLeitnerPosition(factory, k.ExerciseId, (int)TestStage.FreeText, childId: k.ChildId);
        var attemptId = SeedOpenAttempt(plan2, position2, Today());

        await OkJsonAsync(await ReplyAsync(k.Father, id, "Das l kommt doppelt."));

        foreach (var reader in new[] { k.Child, k.Father })
        {
            var held = await NoticeAsync(reader, k, id);
            Assert.Equal(JsonValueKind.Null, held.GetProperty("replyText").ValueKind);
            Assert.True(held.GetProperty("replyWaiting").GetBoolean());
        }
        await AssertProblemAsync(await SeenAsync(k, id), HttpStatusCode.Conflict, "feedback_reply_pending");
        Assert.Null(Row(id).SeenByChildAt);

        WithDb(db => db.TestAttempts.Where(t => t.Id == attemptId)
            .ExecuteUpdate(u => u.SetProperty(t => t.CompletedAt, DateTime.UtcNow)));

        var shown = await NoticeAsync(k.Child, k, id);
        Assert.Equal(("Das l kommt doppelt.", false), (ReplyOf(shown), shown.GetProperty("replyWaiting").GetBoolean()));
        Assert.Equal(HttpStatusCode.NoContent, (await SeenAsync(k, id)).StatusCode);
    }

    /// <summary>
    /// AK 5, through the product: a test started and left with "later" is resumed the same day, so it holds the answer back
    /// until the child submits it. Red if the lock does not count the test screen's own open attempt.
    /// </summary>
    [Fact]
    public async Task Mit_Spaeter_verlassener_Test_haelt_die_Antwort_bis_zur_Abgabe()
    {
        var k = await KidAsync();
        var id = await AskAsync(k);
        await OkJsonAsync(await ReplyAsync(k.Father, id, "Das l kommt doppelt."));
        var attemptId = await TestApi.IdWithKeyAsync(await k.Child.PostAsJsonAsync(k.TestsUrl, new { }), "attemptId");

        Assert.True((await NoticeAsync(k.Child, k, id)).GetProperty("replyWaiting").GetBoolean());

        var answers = new[] { new { itemIndex = 0, givenAnswer = "hallo" }, new { itemIndex = 1, givenAnswer = "tschüss" } };
        await OkJsonAsync(await k.Child.PostAsJsonAsync($"{k.TestsUrl}/{attemptId}/submit", new { answers }));

        Assert.Equal("Das l kommt doppelt.", ReplyOf(await NoticeAsync(k.Child, k, id)));
    }

    /// <summary>
    /// AK 5, what does not hold back - each from the same open attempt, changed one property at a time: an attempt from
    /// yesterday (no longer resumed), a supervisor's own attempt and an attempt on another exercise; and what does: a position
    /// on a build path whose level is the reported exercise. Red if the lock drops the day, the supervisor flag, the exercise
    /// or the build levels.
    /// </summary>
    [Fact]
    public async Task Nur_ein_heutiger_Test_des_Kindes_an_dieser_Uebung_haelt_zurueck()
    {
        var k = await KidAsync();
        var id = await AskAsync(k);
        await OkJsonAsync(await ReplyAsync(k.Father, id, "Das l kommt doppelt."));
        var otherExercise = await TestApi.CreateVocabExerciseAsync(k.Father);
        var (plan2, position2) = TestApi.SeedLeitnerPosition(factory, otherExercise, (int)TestStage.FreeText, childId: k.ChildId);
        var today = Today();
        var attemptId = SeedOpenAttempt(plan2, position2, today);
        async Task<bool> WaitingAsync() => (await NoticeAsync(k.Child, k, id)).GetProperty("replyWaiting").GetBoolean();

        Assert.False(await WaitingAsync());

        // The other exercise builds on the reported one: its test may examine that level.
        WithDb(db =>
        {
            var target = db.Exercises.Include(e => e.Prerequisites).Single(e => e.Id == otherExercise);
            (target.Prerequisites ??= []).Add(db.Exercises.Single(e => e.Id == k.ExerciseId));
            return db.SaveChanges();
        });
        Assert.True(await WaitingAsync());

        WithDb(db => db.TestAttempts.Where(t => t.Id == attemptId).ExecuteUpdate(u => u.SetProperty(t => t.Day, today.AddDays(-1))));
        Assert.False(await WaitingAsync());

        WithDb(db => db.TestAttempts.Where(t => t.Id == attemptId)
            .ExecuteUpdate(u => u.SetProperty(t => t.Day, today).SetProperty(t => t.BySupervisor, true)));
        Assert.False(await WaitingAsync());

        WithDb(db => db.TestAttempts.Where(t => t.Id == attemptId).ExecuteUpdate(u => u.SetProperty(t => t.BySupervisor, false)));
        Assert.True(await WaitingAsync());

        // Review finding: under the same running test, a notice WITHOUT an answer holds nothing back and can be acknowledged.
        var plain = (await OkJsonAsync(await k.Child.PostAsJsonAsync(k.FeedbackUrl, new { text = "Noch eine", itemIndex = 1 })))
            .GetProperty("ids")[0].GetInt32();
        await OkJsonAsync(await ReplyAsync(k.Father, plain, null));
        Assert.False((await NoticeAsync(k.Child, k, plain)).GetProperty("replyWaiting").GetBoolean());
        Assert.Equal(HttpStatusCode.NoContent, (await k.Child.PostAsync($"{k.NoticesUrl}/{plain}/seen", null)).StatusCode);
    }

    /// <summary>
    /// AK 5, the child in question: another child's running test of the same exercise holds nothing back - the lock hangs on
    /// what THIS child is doing (decision 4). Red if the lock does not filter by child.
    /// </summary>
    [Fact]
    public async Task Fremdes_Kind_im_Test_derselben_Uebung_haelt_nichts_zurueck()
    {
        var k = await KidAsync();
        var id = await AskAsync(k);
        await OkJsonAsync(await ReplyAsync(k.Father, id, "Das l kommt doppelt."));
        var siblingId = await TestApi.IdAsync(await k.Father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Geschwister"), pin = "4714" }));
        var (plan2, position2) = TestApi.SeedLeitnerPosition(factory, k.ExerciseId, (int)TestStage.FreeText, childId: siblingId);
        SeedOpenAttempt(plan2, position2, Today());

        var notice = await NoticeAsync(k.Child, k, id);
        Assert.Equal(("Das l kommt doppelt.", false), (ReplyOf(notice), notice.GetProperty("replyWaiting").GetBoolean()));
    }

    /// <summary>
    /// AK 6 (Z1/Z2: no duty pause, no coins for asking): answering books nothing - no ledger line, no penalty. Holds only
    /// today's state. Red once the answer path writes a ledger or penalty row.
    /// </summary>
    [Fact]
    public async Task Antworten_bucht_weder_Hauptbuch_noch_Malus()
    {
        var k = await KidAsync();
        var id = await AskAsync(k);
        (int Ledger, int Penalties) Snapshot() => WithDb(db => (
            db.ChildPointsEntries.Count(e => e.ChildId == k.ChildId),
            db.PositionGoalPenalties.Count(p => p.PlanPositionId == k.PositionId)));
        var before = Snapshot();

        await OkJsonAsync(await ReplyAsync(k.Father, id, "Das l kommt doppelt."));
        await OkJsonAsync(await ReplyAsync(k.Father, id, "Zwei l, wie im Deutschen."));

        Assert.Equal(before, Snapshot());
    }

    /// <summary>
    /// AK 7: the child reads the answer once - after "seen" the notice is gone. And an answer to feedback whose plain "done"
    /// the child already acknowledged raises a fresh notice. Red if <c>SeenByChildAt</c> no longer filters, or the answer does
    /// not reset it.
    /// </summary>
    [Fact]
    public async Task Kind_liest_die_Antwort_genau_einmal()
    {
        var k = await KidAsync();
        var id = await AskAsync(k);
        await OkJsonAsync(await ReplyAsync(k.Father, id, null));
        Assert.Equal(HttpStatusCode.NoContent, (await SeenAsync(k, id)).StatusCode);
        Assert.Empty((await OkJsonAsync(await k.Child.GetAsync(k.NoticesUrl))).EnumerateArray());

        await OkJsonAsync(await ReplyAsync(k.Father, id, "Doch noch ein Tipp: zwei l."));

        Assert.Equal("Doch noch ein Tipp: zwei l.", ReplyOf(await NoticeAsync(k.Child, k, id)));
        Assert.Equal(HttpStatusCode.NoContent, (await SeenAsync(k, id)).StatusCode);
        Assert.Empty((await OkJsonAsync(await k.Child.GetAsync(k.NoticesUrl))).EnumerateArray());
    }

    /// <summary>
    /// AK 8: the first answer holds for every supervisor - a second one gets <c>409 feedback_replied</c> and the first text
    /// stays; the author replaces it before the child read it, not after. Red if the second answer overwrites, or the author
    /// may still replace it after "seen".
    /// </summary>
    [Fact]
    public async Task Erste_Antwort_gilt_der_Autor_ersetzt_nur_vor_dem_Lesen()
    {
        var k = await KidAsync();
        var mother = await MotherAsync(k);
        var id = await AskAsync(k);
        await OkJsonAsync(await ReplyAsync(k.Father, id, "Zwei l."));

        await AssertProblemAsync(await ReplyAsync(mother, id, "Ein l."), HttpStatusCode.Conflict, "feedback_replied");
        Assert.Equal("Zwei l.", Row(id).ReplyText);
        // Done without a text stays allowed for the other supervisor: it keeps the answer (PATCH semantics).
        var seenByMother = await OkJsonAsync(await ReplyAsync(mother, id, null));
        Assert.Equal("Zwei l.", Row(id).ReplyText);
        // Review finding: only the author is offered to replace it - the flag is the reader's, not the row's.
        Assert.False(seenByMother.GetProperty("repliedByMe").GetBoolean());
        Assert.True((await OkJsonAsync(await k.Father.GetAsync($"/api/v1/supervisor/feedback?childId={k.ChildId}")))
            .EnumerateArray().Single(f => f.GetProperty("id").GetInt32() == id).GetProperty("repliedByMe").GetBoolean());

        await OkJsonAsync(await ReplyAsync(k.Father, id, "Zwei l, wie bei hallo."));
        Assert.Equal("Zwei l, wie bei hallo.", ReplyOf(await NoticeAsync(k.Child, k, id)));
        Assert.Equal(HttpStatusCode.NoContent, (await SeenAsync(k, id)).StatusCode);

        await AssertProblemAsync(await ReplyAsync(k.Father, id, "Noch was."), HttpStatusCode.Conflict, "feedback_replied");
        Assert.Equal("Zwei l, wie bei hallo.", Row(id).ReplyText);
    }

    /// <summary>
    /// Decision of the build (brief): opening the feedback again drops the answer like the judgement - a later done would
    /// otherwise hand the child an answer it has read once more. Red if reopening keeps the answer. Since B-1580 only the
    /// author's UNREAD answer can be reopened away (see the two tests below).
    /// </summary>
    [Fact]
    public async Task Wieder_oeffnen_verwirft_die_Antwort()
    {
        var k = await KidAsync();
        var id = await AskAsync(k);
        await OkJsonAsync(await ReplyAsync(k.Father, id, "Zwei l."));

        var reopened = await OkJsonAsync(await ReplyAsync(k.Father, id, null, "Open"));

        Assert.Equal(JsonValueKind.Null, reopened.GetProperty("replyText").ValueKind);
        var row = Row(id);
        Assert.Equal(((string?)null, (DateTime?)null, (int?)null, (DateTime?)null),
            (row.ReplyText, row.RepliedAt, row.RepliedByAdultId, row.ReplySeenAt));

        // Done again: a new answer is a new one, not the one the child already read.
        await OkJsonAsync(await ReplyAsync(k.Father, id, "Ein l."));
        Assert.Equal("Ein l.", ReplyOf(await NoticeAsync(k.Child, k, id)));
    }

    /// <summary>
    /// B-1580 (a): reopening is not a back door around "the first answer holds". Mother answers, the child reads it; the
    /// father may not reopen - not even before the child has read it, since the answer is Mother's. Red if either call
    /// returns 200 (measured before the fix: both did), or if the refusal changes the entry.
    /// </summary>
    [Fact]
    public async Task Wieder_oeffnen_fremder_oder_gelesener_Antwort_wird_abgelehnt()
    {
        var k = await KidAsync();
        var mother = await MotherAsync(k);
        var id = await AskAsync(k);
        await OkJsonAsync(await ReplyAsync(mother, id, "Zwei l."));

        await AssertProblemAsync(await ReplyAsync(k.Father, id, null, "Open"), HttpStatusCode.Conflict, "feedback_replied");

        Assert.Equal(HttpStatusCode.NoContent, (await SeenAsync(k, id)).StatusCode);
        await AssertProblemAsync(await ReplyAsync(mother, id, null, "Open"), HttpStatusCode.Conflict, "feedback_replied");
        var row = Row(id);
        Assert.Equal((FeedbackStatus.Done, "Zwei l."), (row.Status, row.ReplyText));
    }

    /// <summary>
    /// B-1580 review: the child reads the answer after the reopen was checked; the reopen must not drop the now-read answer.
    /// Red if the claim guards only status and outcome for a reopen (measured: reopen then returns normally, not 409-class).
    /// </summary>
    [Fact]
    public async Task Gleichzeitig_gelesene_Antwort_wird_nicht_weggeoeffnet()
    {
        var k = await KidAsync();
        var id = await AskAsync(k);
        await OkJsonAsync(await ReplyAsync(k.Father, id, "Zwei l."));

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        var entry = await db.ExerciseFeedbacks.SingleAsync(f => f.Id == id);
        Assert.Null(ExerciseFeedbackService.CheckChange(entry, FeedbackStatus.Open, null, null, entry.RepliedByAdultId));
        WithDb(other => other.ExerciseFeedbacks.Where(f => f.Id == id).ExecuteUpdate(u => u
            .SetProperty(f => f.SeenByChildAt, DateTime.UtcNow).SetProperty(f => f.ReplySeenAt, DateTime.UtcNow)));

        var thrown = await Record.ExceptionAsync(() => scope.ServiceProvider.GetRequiredService<FeedbackCorrectionService>()
            .JudgeAsync(entry, FeedbackStatus.Open, null, null, entry.RepliedByAdultId, CancellationToken.None));

        Assert.IsType<DbUpdateConcurrencyException>(thrown);
        Assert.Equal("Zwei l.", Row(id).ReplyText);
    }

    /// <summary>
    /// Risk 3: two supervisors answering at once both pass the check; the later write must not land over the first answer.
    /// The race is set up directly (as in <see cref="UrteilWettlaufTests"/>): the entry is read, another answer lands, then
    /// the answer runs with the stale entry. Red if the claim does not check the answer read.
    /// </summary>
    [Fact]
    public async Task Gleichzeitige_zweite_Antwort_ueberschreibt_nicht()
    {
        var k = await KidAsync();
        var id = await AskAsync(k);
        await OkJsonAsync(await ReplyAsync(k.Father, id, null));

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        var entry = await db.ExerciseFeedbacks.SingleAsync(f => f.Id == id);
        Assert.Null(ExerciseFeedbackService.CheckChange(entry, FeedbackStatus.Done, null, "Ein l.", 2));
        WithDb(other => other.ExerciseFeedbacks.Where(f => f.Id == id).ExecuteUpdate(u => u
            .SetProperty(f => f.ReplyText, "Zwei l.").SetProperty(f => f.RepliedAt, DateTime.UtcNow)
            .SetProperty(f => f.RepliedByAdultId, 1)));

        var thrown = await Record.ExceptionAsync(() => scope.ServiceProvider.GetRequiredService<FeedbackCorrectionService>()
            .JudgeAsync(entry, FeedbackStatus.Done, null, "Ein l.", 2, CancellationToken.None));

        Assert.IsType<DbUpdateConcurrencyException>(thrown);
        Assert.Equal("Zwei l.", Row(id).ReplyText);
    }

    /// <summary>
    /// Review finding (risk 3, the other half of the claim): the author replaces an answer the child acknowledged after the
    /// check - the replacement must not land on an answer already read. Red if the claim does not check the answer's "read".
    /// </summary>
    [Fact]
    public async Task Gleichzeitig_gelesene_Antwort_wird_nicht_ersetzt()
    {
        var k = await KidAsync();
        var id = await AskAsync(k);
        await OkJsonAsync(await ReplyAsync(k.Father, id, "Zwei l."));

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        var entry = await db.ExerciseFeedbacks.SingleAsync(f => f.Id == id);
        Assert.Null(ExerciseFeedbackService.CheckChange(entry, FeedbackStatus.Done, null, "Ein l.", entry.RepliedByAdultId));
        WithDb(other => other.ExerciseFeedbacks.Where(f => f.Id == id).ExecuteUpdate(u => u
            .SetProperty(f => f.SeenByChildAt, DateTime.UtcNow).SetProperty(f => f.ReplySeenAt, DateTime.UtcNow)));

        var thrown = await Record.ExceptionAsync(() => scope.ServiceProvider.GetRequiredService<FeedbackCorrectionService>()
            .JudgeAsync(entry, FeedbackStatus.Done, null, "Ein l.", entry.RepliedByAdultId, CancellationToken.None));

        Assert.IsType<DbUpdateConcurrencyException>(thrown);
        Assert.Equal("Zwei l.", Row(id).ReplyText);
    }

    /// <summary>
    /// Review finding: the child acknowledges with the answer it was shown (<c>repliedAt</c>); an answer replaced since is not
    /// marked read - 409 <c>feedback_reply_changed</c>, and the notice carries the new text. Acknowledging the shown one
    /// works and marks it read. Red if "seen" ignores the shown answer.
    /// </summary>
    [Fact]
    public async Task Ersetzte_Antwort_wird_nicht_ungesehen_quittiert()
    {
        var k = await KidAsync();
        var id = await AskAsync(k);
        await OkJsonAsync(await ReplyAsync(k.Father, id, "Zwei l."));
        var shown = (await NoticeAsync(k.Child, k, id)).GetProperty("repliedAt").GetString()!;
        // A later instant for certain: the clock may not move between two requests.
        WithDb(db => db.ExerciseFeedbacks.Where(f => f.Id == id)
            .ExecuteUpdate(u => u.SetProperty(f => f.RepliedAt, f => f.RepliedAt!.Value.AddSeconds(-5))));
        var older = (await NoticeAsync(k.Child, k, id)).GetProperty("repliedAt").GetString()!;
        Assert.NotEqual(shown, older);

        // The notice the child holds is the older one; the father has replaced the answer meanwhile.
        await AssertProblemAsync(
            await k.Child.PostAsync($"{k.NoticesUrl}/{id}/seen?repliedAt={Uri.EscapeDataString(shown)}", null),
            HttpStatusCode.Conflict, "feedback_reply_changed");
        Assert.Null(Row(id).ReplySeenAt);

        Assert.Equal(HttpStatusCode.NoContent,
            (await k.Child.PostAsync($"{k.NoticesUrl}/{id}/seen?repliedAt={Uri.EscapeDataString(older)}", null)).StatusCode);
        Assert.NotNull(Row(id).ReplySeenAt);
    }

    /// <summary>
    /// Review finding: the notice showed no answer, the father answers meanwhile - an acknowledgement without an answer must
    /// not mark the new one read. Red if a missing <c>repliedAt</c> skips the comparison.
    /// </summary>
    [Fact]
    public async Task Antwort_nach_dem_Zeigen_wird_nicht_ohne_Zeigen_quittiert()
    {
        var k = await KidAsync();
        var id = await AskAsync(k);
        await OkJsonAsync(await ReplyAsync(k.Father, id, null));
        Assert.Equal(JsonValueKind.Null, (await NoticeAsync(k.Child, k, id)).GetProperty("repliedAt").ValueKind);

        await OkJsonAsync(await ReplyAsync(k.Father, id, "Zwei l."));
        await AssertProblemAsync(await k.Child.PostAsync($"{k.NoticesUrl}/{id}/seen", null), HttpStatusCode.Conflict,
            "feedback_reply_changed");
        Assert.Null(Row(id).SeenByChildAt);
        Assert.Null(Row(id).ReplySeenAt);

        Assert.Equal(HttpStatusCode.NoContent, (await SeenAsync(k, id)).StatusCode);
        Assert.NotNull(Row(id).ReplySeenAt);
    }

    /// <summary>
    /// Review finding: a new judgement after the child read the answer raises a fresh notice, but the answer stays read - its
    /// author still cannot replace it. Red if "read" hangs on the notice's <c>SeenByChildAt</c> (the judgement resets it).
    /// </summary>
    [Fact]
    public async Task Neues_Urteil_macht_eine_gelesene_Antwort_nicht_ersetzbar()
    {
        var k = await KidAsync();
        var id = await AskAsync(k);
        await OkJsonAsync(await ReplyAsync(k.Father, id, "Zwei l."));
        Assert.Equal(HttpStatusCode.NoContent, (await SeenAsync(k, id)).StatusCode);

        await OkJsonAsync(await k.Father.PatchAsJsonAsync($"/api/v1/supervisor/feedback/{id}",
            new { status = "Done", outcome = "Rejected" }));
        Assert.Null(Row(id).SeenByChildAt);

        await AssertProblemAsync(await ReplyAsync(k.Father, id, "Ein l."), HttpStatusCode.Conflict, "feedback_replied");
        Assert.Equal("Zwei l.", Row(id).ReplyText);
    }
}
