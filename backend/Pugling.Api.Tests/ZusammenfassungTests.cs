using System.Net;
using System.Net.Http.Json;
using System.Reflection;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Pugling.Agent.Creator;
using Pugling.Api.Data;
using Pugling.Api.Models;
using Pugling.Client;

namespace Pugling.Api.Tests;

/// <summary>
/// B-739: the summary of an evaluated day - written over <c>PUT …/evaluations/{day}/summary</c>, read on the day's rows of the
/// supervisor's evaluation, never by the child. Today is Monday 2026-11-30 (frozen); the child answered on Friday the 27th and
/// today, Sunday is free and empty. Each case names the change that turns it red.
/// </summary>
public class ZusammenfassungTests : IClassFixture<LerntageWebAppFactory>
{
    private static readonly DateOnly Today = new(2026, 11, 30);
    private static readonly DateOnly Sunday = Today.AddDays(-1);
    private static readonly DateOnly Friday = Today.AddDays(-3);

    private const string ChildPin = "7532";

    private readonly LerntageWebAppFactory factory;

    public ZusammenfassungTests(LerntageWebAppFactory factory)
    {
        this.factory = factory;
        factory.Clock.FreezeAt(new DateTimeOffset(2026, 11, 30, 12, 0, 0, TimeSpan.Zero));
    }

    private sealed record Setup(HttpClient Father, int ChildId)
    {
        public string Url => $"/api/v1/supervisor/children/{ChildId}/evaluations";
        public string SummaryUrl(DateOnly day) => $"{Url}/{day:yyyy-MM-dd}/summary";
    }

    // A fresh child with one answer on Friday (a closed, evaluated day) and one today (a live row); not introduced, so no other
    // day gets a row from the introduction stamp.
    private async Task<Setup> SetupAsync()
    {
        var father = await TestApi.AdultAsync(factory);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Zusammenfassung-Kind"), pin = ChildPin }));
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father);
        var (_, positionId) = TestApi.SeedLeitnerPosition(factory, exerciseId, (int)TestStage.FreeText, childId: childId,
            introduced: false);
        Write(db =>
        {
            var item = db.ExerciseItems.Where(i => i.ExerciseId == exerciseId).OrderBy(i => i.OrderIndex).First();
            foreach (var (day, correct) in new[] { (Friday, true), (Today, false) })
                db.ItemReviewEvents.Add(new ItemReviewEvent
                {
                    ChildId = childId,
                    ItemId = item.Id,
                    ExerciseId = exerciseId,
                    VocabularyId = item.VocabularyId,
                    PlanPositionId = positionId,
                    Source = ItemReviewSource.Practice,
                    StageValue = (int)TestStage.FreeText,
                    GivenAnswer = "hallo",
                    WasCorrect = correct,
                    BoxBefore = 1,
                    Day = day,
                    At = day.ToDateTime(new TimeOnly(9, 0), DateTimeKind.Utc),
                });
        });
        return new Setup(father, childId);
    }

    private void Write(Action<PuglingDbContext> change)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        change(db);
        db.SaveChanges();
    }

    private T Read<T>(Func<PuglingDbContext, T> read)
    {
        using var scope = factory.Services.CreateScope();
        return read(scope.ServiceProvider.GetRequiredService<PuglingDbContext>());
    }

    private static async Task<JsonElement> OkJsonAsync(HttpResponseMessage res)
    {
        Assert.True(res.IsSuccessStatusCode, $"{(int)res.StatusCode}: {await res.Content.ReadAsStringAsync()}");
        return await res.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static async Task AssertCodeAsync(HttpResponseMessage res, HttpStatusCode status, string code)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.StatusCode == status, $"{(int)res.StatusCode}: {body}");
        Assert.Equal(code, JsonDocument.Parse(body).RootElement.GetProperty("code").GetString());
    }

    /// <summary>
    /// AK 4: the stored text comes back trimmed and appears on the closed day's row of the evaluation - and not on today's live
    /// row. Red if the list stops attaching the summaries (Friday's row has none) or attaches one to a live row.
    /// </summary>
    [Fact]
    public async Task Zusammenfassung_steht_an_der_Tagesauswertung_des_Tages()
    {
        var s = await SetupAsync();
        var text = $"Freitag lief gut: ein Wort richtig. {Guid.NewGuid():N}";

        var stored = await OkJsonAsync(await s.Father.PutAsJsonAsync(s.SummaryUrl(Friday), new { text = $"  {text}  " }));
        Assert.Equal(text, stored.GetProperty("text").GetString());
        Assert.Equal("2026-11-27", stored.GetProperty("day").GetString());

        var rows = (await OkJsonAsync(await s.Father.GetAsync(s.Url))).EnumerateArray().ToList();
        var friday = Assert.Single(rows, r => r.GetProperty("day").GetString() == "2026-11-27");
        Assert.Equal(text, friday.GetProperty("summary").GetString());
        var live = rows.Where(r => r.GetProperty("live").GetBoolean()).ToList();
        Assert.NotEmpty(live);
        Assert.All(live, r => Assert.Equal(JsonValueKind.Null, r.GetProperty("summary").ValueKind));
    }

    /// <summary>
    /// B-1432 AK 1 and 2: a catch-up for the day (an answer of Friday written after the day was evaluated) reevaluates it on the
    /// next read, and the summary written before stays readable but carries <c>summaryStale: true</c> on every row of the day; a
    /// new write clears the flag. Red if the comparison is missing or reversed (no flag after the catch-up, or a flag before it),
    /// or if the flag sticks after the rewrite.
    /// </summary>
    [Fact]
    public async Task Nachtrag_kennzeichnet_die_Zusammenfassung_als_veraltet()
    {
        var s = await SetupAsync();
        await OkJsonAsync(await s.Father.PutAsJsonAsync(s.SummaryUrl(Friday), new { text = "vor dem Nachtrag" }));
        Assert.All(await FridayRowsAsync(s), r => Assert.False(r.GetProperty("summaryStale").GetBoolean()));

        // The catch-up: one more answer of Friday, written today after the day was stored.
        Write(db =>
        {
            var first = db.ItemReviewEvents.First(e => e.ChildId == s.ChildId && e.Day == Friday);
            db.ItemReviewEvents.Add(new ItemReviewEvent
            {
                ChildId = first.ChildId,
                ItemId = first.ItemId,
                ExerciseId = first.ExerciseId,
                VocabularyId = first.VocabularyId,
                PlanPositionId = first.PlanPositionId,
                Source = ItemReviewSource.Practice,
                StageValue = first.StageValue,
                GivenAnswer = "hallo",
                WasCorrect = true,
                BoxBefore = 1,
                Day = Friday,
                At = new DateTime(2026, 11, 30, 12, 1, 0, DateTimeKind.Utc),
            });
        });
        factory.Clock.FreezeAt(new DateTimeOffset(2026, 11, 30, 12, 5, 0, TimeSpan.Zero));

        var stale = await FridayRowsAsync(s);
        Assert.All(stale, r => Assert.True(r.GetProperty("summaryStale").GetBoolean()));
        Assert.All(stale, r => Assert.Equal("vor dem Nachtrag", r.GetProperty("summary").GetString()));

        await OkJsonAsync(await s.Father.PutAsJsonAsync(s.SummaryUrl(Friday), new { text = "nach dem Nachtrag" }));
        Assert.All(await FridayRowsAsync(s), r => Assert.False(r.GetProperty("summaryStale").GetBoolean()));
    }

    private static async Task<List<JsonElement>> FridayRowsAsync(Setup s)
    {
        var rows = (await OkJsonAsync(await s.Father.GetAsync(s.Url))).EnumerateArray()
            .Where(r => r.GetProperty("day").GetString() == "2026-11-27").ToList();
        Assert.NotEmpty(rows);
        return rows;
    }

    /// <summary>
    /// A second write for the same day replaces the text instead of adding a row (the agent may run twice a night). Red if the
    /// upsert inserts unconditionally (the unique index fails the second write) or keeps the first text.
    /// </summary>
    [Fact]
    public async Task Zweiter_Lauf_ersetzt_den_Text()
    {
        var s = await SetupAsync();
        await OkJsonAsync(await s.Father.PutAsJsonAsync(s.SummaryUrl(Friday), new { text = "erste Fassung" }));
        await OkJsonAsync(await s.Father.PutAsJsonAsync(s.SummaryUrl(Friday), new { text = "zweite Fassung" }));

        var texts = Read(db => db.DailySummaries.Where(d => d.ChildId == s.ChildId).Select(d => d.Text).ToList());
        Assert.Equal(["zweite Fassung"], texts);
    }

    /// <summary>
    /// A day without stored figures takes no summary - today (running), a gap day (Sunday: nothing practised, no duty) and a
    /// day before the 28-day window - each <c>409 day_not_evaluated</c>, and nothing is stored. Red if the day check goes:
    /// the text would stand where no figure is beside it.
    /// </summary>
    [Fact]
    public async Task Tag_ohne_Auswertung_nimmt_keine_Zusammenfassung()
    {
        var s = await SetupAsync();
        foreach (var day in new[] { Today, Sunday, Today.AddDays(-40) })
            await AssertCodeAsync(await s.Father.PutAsJsonAsync(s.SummaryUrl(day), new { text = "nichts" }),
                HttpStatusCode.Conflict, "day_not_evaluated");

        Assert.Equal(0, Read(db => db.DailySummaries.Count(d => d.ChildId == s.ChildId)));
    }

    /// <summary>
    /// B-1430: the 28-day window holds even for a day that still has stored rows. A day 35 days back with a row takes no summary
    /// (<c>409 day_not_evaluated</c>, nothing stored); the oldest day in the window (today - 28) takes one. Red if the window check
    /// goes (the old day is stored) or is one day too narrow (the oldest day is refused).
    /// </summary>
    [Fact]
    public async Task Fenster_gilt_auch_fuer_einen_alten_Tag_mit_Zeilen()
    {
        var s = await SetupAsync();
        var outside = Today.AddDays(-35);
        var oldest = Today.AddDays(-DailyEvaluationService.WindowDays);
        Write(db =>
        {
            foreach (var day in new[] { outside, oldest })
            {
                db.DailyEvaluations.Add(new DailyEvaluation { ChildId = s.ChildId, Day = day, CorrectAnswers = 3 });
                db.EvaluatedDays.Add(new EvaluatedDay { ChildId = s.ChildId, Day = day, CreatedAt = new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc) });
            }
        });

        await AssertCodeAsync(await s.Father.PutAsJsonAsync(s.SummaryUrl(outside), new { text = "zu alt" }),
            HttpStatusCode.Conflict, "day_not_evaluated");
        await OkJsonAsync(await s.Father.PutAsJsonAsync(s.SummaryUrl(oldest), new { text = "gerade noch" }));

        Assert.Equal([oldest], Read(db => db.DailySummaries.Where(d => d.ChildId == s.ChildId).Select(d => d.Day).ToList()));
    }

    /// <summary>
    /// The text is 1 to 1000 characters after trimming: blank and too long are <c>400 validation_error</c>. Red if a bound goes.
    /// </summary>
    [Fact]
    public async Task Leerer_oder_zu_langer_Text_ist_ein_Fehler()
    {
        var s = await SetupAsync();
        foreach (var text in new[] { "   ", new string('x', 1001) })
            await AssertCodeAsync(await s.Father.PutAsJsonAsync(s.SummaryUrl(Friday), new { text }),
                HttpStatusCode.BadRequest, "validation_error");

        // Exactly the bound is accepted - the check is "more than", not "at least".
        await OkJsonAsync(await s.Father.PutAsJsonAsync(s.SummaryUrl(Friday), new { text = new string('x', 1000) }));
    }

    /// <summary>
    /// AK 7: the write takes the supervisor claim and ownership - a creator-only account 403, a foreign father 404, the child
    /// itself 403 - and none of them stores anything. Red if a gate is missing.
    /// </summary>
    [Fact]
    public async Task Schreiben_prueft_Rolle_und_Eigentum()
    {
        var s = await SetupAsync();
        var teacher = await TestApi.AdultAsync(factory, id: 2, pin: "9999");
        var stranger = await TestApi.AdultAsync(factory, id: 3, pin: "0001");
        var child = await TestApi.ChildAsync(factory, s.ChildId, ChildPin);
        var body = new { text = "fremd" };

        Assert.Equal(HttpStatusCode.Forbidden, (await teacher.PutAsJsonAsync(s.SummaryUrl(Friday), body)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.PutAsJsonAsync(s.SummaryUrl(Friday), body)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await child.PutAsJsonAsync(s.SummaryUrl(Friday), body)).StatusCode);
        Assert.Equal(0, Read(db => db.DailySummaries.Count(d => d.ChildId == s.ChildId)));
    }

    /// <summary>
    /// AK 4, the child's side: the child's own curve (the one evaluation path a student reads) does not carry the text, and no
    /// student action returns one of the two summary-carrying types. Red if a student action starts returning
    /// <see cref="DailyEvaluationResponse"/> or <see cref="DailySummaryResponse"/>, or the curve picks the text up.
    /// </summary>
    [Fact]
    public async Task Sohn_sieht_die_Zusammenfassung_nicht()
    {
        var s = await SetupAsync();
        var marker = $"geheim-{Guid.NewGuid():N}";
        await OkJsonAsync(await s.Father.PutAsJsonAsync(s.SummaryUrl(Friday), new { text = marker }));
        var child = await TestApi.ChildAsync(factory, s.ChildId, ChildPin);

        var curve = await child.GetAsync($"/api/v1/student/children/{s.ChildId}/progress-curve");
        Assert.True(curve.IsSuccessStatusCode, $"{(int)curve.StatusCode}");
        Assert.DoesNotContain(marker, await curve.Content.ReadAsStringAsync());

        var carrying = new[] { typeof(DailyEvaluationResponse), typeof(DailySummaryResponse) };
        var studentActions = typeof(Program).Assembly.GetTypes()
            .Where(t => typeof(ControllerBase).IsAssignableFrom(t) && t.Namespace == "Pugling.Api.Controllers.Student")
            .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            .ToList();
        Assert.NotEmpty(studentActions);
        Assert.DoesNotContain(studentActions, m => carrying.Any(c => Mentions(m.ReturnType, c)));
    }

    /// <summary>Whether <paramref name="type"/> is <paramref name="target"/> or wraps it in a generic (Task, ActionResult, lists).</summary>
    private static bool Mentions(Type type, Type target) =>
        type == target || (type.IsGenericType && type.GetGenericArguments().Any(a => Mentions(a, target)))
        || (type.IsArray && Mentions(type.GetElementType()!, target));

    // ---- the agent's verb `summary` ----

    // The agent on the father's account against this server; only the summary path is wired, the other verbs are not used.
    private AgentCommands SummaryAgent(FakeChatClient chat)
    {
        var http = factory.CreateDefaultClient(AuthHandler.Standalone(new PuglingClientOptions
        {
            BaseUrl = "http://localhost",
            AccountId = 1,
            Pin = "0000",
        }));
        var supervisor = new SupervisorApi(http);
        var writer = new DaySummaryWriter(chat, supervisor, Options.Create(new AgentOptions { RepairAttempts = 1 }),
            NullLogger<DaySummaryWriter>.Instance);
        return new AgentCommands(new CreatorApi(http), supervisor, null!, null!, null!, null!, null!, null!, writer);
    }

    private static CommandLine Summary(int childId, DateOnly day, params string[] more) =>
        CommandLine.Parse(["summary", "--child", $"{childId}", "--day", $"{day:yyyy-MM-dd}", .. more]);

    private string? StoredText(int childId, DateOnly day) =>
        Read(db => db.DailySummaries.Where(d => d.ChildId == childId && d.Day == day).Select(d => d.Text).SingleOrDefault());

    /// <summary>
    /// The verb writes the model's sentences through the endpoint, and the model saw the day's figures. Red if the verb stops
    /// writing, or the prompt loses the figures (no "1 richtig").
    /// </summary>
    [Fact]
    public async Task Agent_schreibt_die_Zusammenfassung_an_den_Tag()
    {
        var s = await SetupAsync();
        var chat = new FakeChatClient("""{"text":"Am Freitag hat er 1 Wort richtig beantwortet. Ein ruhiger Tag."}""");

        Assert.Equal(0, await SummaryAgent(chat).RunAsync(Summary(s.ChildId, Friday), CancellationToken.None));

        Assert.Equal("Am Freitag hat er 1 Wort richtig beantwortet. Ein ruhiger Tag.", StoredText(s.ChildId, Friday));
        Assert.Contains("1 richtig", string.Join(" ", chat.LastMessages.Select(m => m.Text)));
    }

    /// <summary>
    /// C# decides which numbers may stand: a draft with a figure the day does not hold goes back once, and the repaired draft is
    /// stored. Red if the number check goes (the invented "42" would be stored) or the repair round goes (exit 1).
    /// </summary>
    [Fact]
    public async Task Erfundene_Zahl_geht_in_die_Reparatur_Runde()
    {
        var s = await SetupAsync();
        var chat = new FakeChatClient(
            """{"text":"Am Freitag hat er 42 Wörter geübt."}""",
            """{"text":"Am Freitag hat er ein Wort geübt."}""");

        Assert.Equal(0, await SummaryAgent(chat).RunAsync(Summary(s.ChildId, Friday), CancellationToken.None));

        Assert.Equal(2, chat.Calls);
        Assert.Equal("Am Freitag hat er ein Wort geübt.", StoredText(s.ChildId, Friday));
        Assert.Contains("42", chat.LastMessages.Last().Text);
    }

    /// <summary>
    /// A draft that breaks the rules after the repair round is not stored (exit 1) - too many sentences here. Red if the
    /// sentence limit goes or a failed draft is written anyway.
    /// </summary>
    [Fact]
    public async Task Regelbruch_nach_der_Reparatur_speichert_nichts()
    {
        var s = await SetupAsync();
        var chat = new FakeChatClient("""{"text":"Eins. Zwei. Drei. Vier."}""");

        Assert.Equal(1, await SummaryAgent(chat).RunAsync(Summary(s.ChildId, Friday), CancellationToken.None));

        Assert.Equal(2, chat.Calls);
        Assert.Null(StoredText(s.ChildId, Friday));
    }

    /// <summary>
    /// A day without stored figures (Sunday, a gap) asks no model and writes nothing (exit 3); a dry run asks the model but
    /// writes nothing (exit 0). Red if the gap day reaches the model, or the dry run stores.
    /// </summary>
    [Fact]
    public async Task Lueckentag_und_Trockenlauf_speichern_nichts()
    {
        var s = await SetupAsync();
        var chat = new FakeChatClient("""{"text":"Ein ruhiger Tag."}""");
        var agent = SummaryAgent(chat);

        Assert.Equal(3, await agent.RunAsync(Summary(s.ChildId, Sunday), CancellationToken.None));
        Assert.Equal(0, chat.Calls);

        Assert.Equal(0, await agent.RunAsync(Summary(s.ChildId, Friday, "--dry-run"), CancellationToken.None));
        Assert.Equal(1, chat.Calls);
        Assert.Null(StoredText(s.ChildId, Friday));
    }

    /// <summary>
    /// B-1432 decision 1 ("the next summary run replaces it"): the nightly run without <c>--day</c> writes yesterday and also every
    /// day of the window whose summary a catch-up made stale - otherwise a catch-up for an older day kept its flag until someone
    /// passed <c>--day</c> by hand. Here "yesterday" of the agent's real clock has no rows on the frozen server, so only the
    /// stale Friday is written. Red if the run writes only yesterday (Friday keeps the old text and the flag).
    /// </summary>
    [Fact]
    public async Task Nachtlauf_schreibt_veraltete_Tage_im_Fenster_neu()
    {
        var s = await SetupAsync();
        await OkJsonAsync(await s.Father.PutAsJsonAsync(s.SummaryUrl(Friday), new { text = "vor dem Nachtrag" }));
        Write(db =>
        {
            var first = db.ItemReviewEvents.First(e => e.ChildId == s.ChildId && e.Day == Friday);
            db.ItemReviewEvents.Add(new ItemReviewEvent
            {
                ChildId = first.ChildId,
                ItemId = first.ItemId,
                ExerciseId = first.ExerciseId,
                VocabularyId = first.VocabularyId,
                PlanPositionId = first.PlanPositionId,
                Source = ItemReviewSource.Practice,
                StageValue = first.StageValue,
                GivenAnswer = "hallo",
                WasCorrect = true,
                BoxBefore = 1,
                Day = Friday,
                At = new DateTime(2026, 11, 30, 12, 1, 0, DateTimeKind.Utc),
            });
        });
        factory.Clock.FreezeAt(new DateTimeOffset(2026, 11, 30, 12, 5, 0, TimeSpan.Zero));
        Assert.All(await FridayRowsAsync(s), r => Assert.True(r.GetProperty("summaryStale").GetBoolean()));
        var chat = new FakeChatClient("""{"text":"Am Freitag hat er 2 Wörter richtig beantwortet."}""");

        Assert.Equal(0, await SummaryAgent(chat).RunAsync(CommandLine.Parse(["summary", "--child", $"{s.ChildId}"]),
            CancellationToken.None));

        Assert.Equal("Am Freitag hat er 2 Wörter richtig beantwortet.", StoredText(s.ChildId, Friday));
        Assert.All(await FridayRowsAsync(s), r => Assert.False(r.GetProperty("summaryStale").GetBoolean()));
    }

    /// <summary>
    /// Merge review, finding 3: the nightly run finds a stale day behind the server's first page. Five subjects over the 27 closed
    /// days of the list's window are 135 rows, newest first, so the oldest day lies past row 100. Red if the writer reads only
    /// the default window (one call without <c>take</c>): the stale day is not found.
    /// </summary>
    [Fact]
    public async Task Veraltete_Tage_werden_auch_hinter_der_ersten_Seite_gefunden()
    {
        var father = await TestApi.AdultAsync(factory);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Seitenkind"), pin = ChildPin }));
        // The oldest day the list reads (its window is today and the 27 days before).
        var first = Today.AddDays(-27);
        var evaluatedAt = new DateTime(2026, 11, 29, 20, 0, 0, DateTimeKind.Utc);
        Write(db =>
        {
            var subjects = Enumerable.Range(1, 5).Select(i => new Subject { Name = TestApi.UniqueName($"Seitenfach {i}") }).ToList();
            db.Subjects.AddRange(subjects);
            db.SaveChanges();
            for (var day = first; day < Today; day = day.AddDays(1))
            {
                db.EvaluatedDays.Add(new EvaluatedDay { ChildId = childId, Day = day, CreatedAt = evaluatedAt });
                foreach (var subject in subjects)
                    db.DailyEvaluations.Add(new DailyEvaluation { ChildId = childId, Day = day, SubjectId = subject.Id, CorrectAnswers = 1 });
            }
            db.DailySummaries.Add(new DailySummary
            {
                ChildId = childId,
                Day = first,
                Text = "vor dem Nachtrag",
                WrittenAt = evaluatedAt.AddDays(-20),
            });
        });
        var supervisor = new SupervisorApi(factory.CreateDefaultClient(AuthHandler.Standalone(new PuglingClientOptions
        {
            BaseUrl = "http://localhost",
            AccountId = 1,
            Pin = "0000",
        })));
        var window = await supervisor.ListEvaluationsPageAsync(childId);
        Assert.True(window.TotalCount > 100, $"{window.TotalCount}");
        var writer = new DaySummaryWriter(new FakeChatClient("{}"), supervisor, Options.Create(new AgentOptions()),
            NullLogger<DaySummaryWriter>.Instance);

        Assert.Equal([first], await writer.StaleDaysAsync(childId, CancellationToken.None));
    }

    /// <summary>
    /// B-1431: the date the agent shows the model may stand in the text - day, month and year of the summarised day - and a digit
    /// run too long for an <c>int</c> is a rule breach, not a crash. Red if month or year are missing from the allowed numbers (two
    /// breaches for "27.11.2026"), or if the parse goes back to <c>int.Parse</c> (an <c>OverflowException</c>).
    /// </summary>
    [Fact]
    public void Zahlencheck_laesst_das_Datum_zu_und_wirft_nie()
    {
        var day = new DateOnly(2026, 11, 27);
        DailyEvaluationResponse[] rows =
        [
            new(day, 1, "Englisch", 1, 0, 0, 4, 1, 300, new Dictionary<string, int>(), 1, 0, false, null, null, false),
        ];
        var allowed = DaySummaryWriter.AllowedNumbers(day, rows);

        Assert.Empty(DaySummaryWriter.Validate("Am 27.11.2026 hat er 4 Wörter richtig beantwortet.", allowed));
        var huge = DaySummaryWriter.Validate("Er hat 123456789012 Wörter geübt.", allowed);
        Assert.Contains(huge, v => v.Contains("123456789012", StringComparison.Ordinal));
    }
}
