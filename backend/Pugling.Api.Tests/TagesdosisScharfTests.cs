using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1038: on a day the position holds a task of an enforced day plan, the task's new words are the dose - the round, the answer
/// check, the test portion and the supervisor's position view read it; 0 means no new words. Enforced plans are seeded in the
/// database (the API cannot switch the mode before B-737). Today is Monday 2026-11-30, noon. The position plays six words with a
/// stored dose of 2; words 0 and 1 are known and due today, word 5 is known and due later. Each case names the change that turns it
/// red.
/// </summary>
public class TagesdosisScharfTests : IClassFixture<LerntageWebAppFactory>
{
    private static readonly DateOnly Today = new(2026, 11, 30);
    private const string ChildPin = "5813";

    private readonly LerntageWebAppFactory factory;

    public TagesdosisScharfTests(LerntageWebAppFactory factory)
    {
        this.factory = factory;
        factory.Clock.FreezeAt(new DateTimeOffset(2026, 11, 30, 12, 0, 0, TimeSpan.Zero));
    }

    private sealed record Setup(HttpClient Father, int ChildId, int PlanId, int PositionId)
    {
        public string PositionUrl => $"/api/v1/supervisor/study-plans/{PlanId}/positions/{PositionId}";
    }

    private async Task<Setup> SetupAsync()
    {
        var father = await TestApi.AdultAsync(factory);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Dosis-Kind"), pin = ChildPin }));
        var words = new[] { ("one", "eins"), ("two", "zwei"), ("three", "drei"), ("four", "vier"), ("five", "fünf"), ("six", "sechs") };
        var (planId, positionId) = TestApi.SeedLeitnerPosition(factory, await TestApi.CreateVocabExerciseAsync(father, words),
            (int)TestStage.FreeText, childId: childId, introduced: false);
        Write(db =>
        {
            var plan = db.StudyPlans.Single(p => p.Id == planId);
            plan.StartDate = Today.AddDays(-7);
            plan.EndDate = Today.AddDays(30);
            var pos = db.PlanPositions.Single(p => p.Id == positionId);
            pos.NewItemsPerDay = 2;
            pos.CreatedAt = plan.StartDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            foreach (var i in new[] { 0, 1 })
                db.PositionItemProgress.Add(new PositionItemProgress
                {
                    PlanPositionId = positionId,
                    ExerciseId = TestApi.ExerciseOf(db, positionId),
                    ItemIndex = i,
                    Box = 2,
                    DueOn = Today,
                    IntroducedAt = Today.AddDays(-3),
                    ImprintedAt = Today.AddDays(-3),
                });
            // Word 5 is known and not due: a test without a dose checks every known word (3), one with a dose only the due ones.
            db.PositionItemProgress.Add(new PositionItemProgress
            {
                PlanPositionId = positionId,
                ExerciseId = TestApi.ExerciseOf(db, positionId),
                ItemIndex = 5,
                Box = 4,
                DueOn = Today.AddDays(5),
                IntroducedAt = Today.AddDays(-3),
                ImprintedAt = Today.AddDays(-3),
            });
        });
        return new Setup(father, childId, planId, positionId);
    }

    private void DayPlan(Setup s, PlannerMode mode, int newWords) => Write(db =>
        db.DailyPlans.Add(new DailyPlan
        {
            ChildId = s.ChildId,
            Day = Today,
            Mode = mode,
            NewWordsBudget = newWords,
            CreatedAt = Today.ToDateTime(new TimeOnly(6, 0), DateTimeKind.Utc),
            Tasks =
            [
                new DailyTask
                {
                    PlanPositionId = s.PositionId, ExerciseId = TestApi.ExerciseOf(db, s.PositionId), ExerciseTitle = "Aufgabe",
                    Order = 1, NewWords = newWords, Reason = "Test",
                },
            ],
        }));

    private void Write(Action<PuglingDbContext> change)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        change(db);
        db.SaveChanges();
    }

    private async Task<List<int>> RoundAsync(Setup s)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        var pos = await db.PlanPositions.Include(p => p.Exercise).ThenInclude(e => e!.Prerequisites).Include(p => p.StudyPlan)
            .SingleAsync(p => p.Id == s.PositionId);
        var round = await scope.ServiceProvider.GetRequiredService<PositionPlayService>()
            .DueItemIndicesAsync(pos, Today, ct: CancellationToken.None);
        return [.. round.Order()];
    }

    /// <summary>
    /// AK 1 and AK 3, the round: an enforced task with 0 new words brings only the two due words, one with 3 brings three new ones
    /// beside them; a shadow task (0) and no plan leave the stored dose of 2. Red when a task with 0 introduces words (the old
    /// "0 = no dose"), a task with 3 brings the position's 2, or a shadow plan sets the dose. The row without a plan is the
    /// statement of intent for AK 3 (no change of this story turns it red; it holds the old behaviour).
    /// </summary>
    [Theory]
    [InlineData("Enforced", 0, new[] { 0, 1 })]
    [InlineData("Enforced", 3, new[] { 0, 1, 2, 3, 4 })]
    [InlineData("Shadow", 0, new[] { 0, 1, 2, 3 })]
    [InlineData("", 0, new[] { 0, 1, 2, 3 })]
    public async Task Runde_Bringt_Die_Neuen_Woerter_Der_Aufgabe(string mode, int newWords, int[] expected)
    {
        var s = await SetupAsync();
        if (mode != "") DayPlan(s, Enum.Parse<PlannerMode>(mode), newWords);

        Assert.Equal(expected, await RoundAsync(s));
    }

    /// <summary>
    /// B-1203: a task the supervisor struck sets no dose any more - the round falls back to the position's stored dose of 2. Red when
    /// the dose reader keeps reading a struck task (the round then stays at the two due words of the task's 0).
    /// </summary>
    [Fact]
    public async Task Gestrichene_Aufgabe_Setzt_Keine_Dosis()
    {
        var s = await SetupAsync();
        DayPlan(s, PlannerMode.Enforced, 0);
        Write(db => db.DailyTasks.Single(t => t.PlanPositionId == s.PositionId).StruckAt = DateTime.UtcNow);

        Assert.Equal([0, 1, 2, 3], await RoundAsync(s));
    }

    /// <summary>
    /// AK 1, the answer check: under a task with 0 new words the round is the dose's wall - a review of the new word 3 outside it
    /// answers 404 and introduces nothing. Red when the check reads "0 = no dose" and lets the word in.
    /// </summary>
    [Fact]
    public async Task Antwort_Ausserhalb_Der_Runde_Wird_Abgewiesen()
    {
        var s = await SetupAsync();
        DayPlan(s, PlannerMode.Enforced, 0);
        var child = await TestApi.ChildAsync(factory, s.ChildId, ChildPin);

        var sessionId = await TestApi.StartPositionSessionAsync(child, s.PlanId, s.PositionId);
        var res = await TestApi.PositionReviewAsync(child, s.PlanId, s.PositionId, sessionId, itemIndex: 3, givenAnswer: "vier");

        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
        using var scope = factory.Services.CreateScope();
        Assert.False(scope.ServiceProvider.GetRequiredService<PuglingDbContext>().PositionItemProgress
            .Any(p => p.PlanPositionId == s.PositionId && p.ItemIndex == 3 && p.IntroducedAt != null));
    }

    /// <summary>
    /// AK 1, the test: under a task with 0 new words the child's test checks the two due words and introduces none cold. Red when
    /// the portion adds the stored dose's two new words (4), or reads 0 as "no dose" and checks every known word (3).
    /// </summary>
    [Fact]
    public async Task Test_Bringt_Keine_Neuen_Woerter_Ohne_Neue_In_Der_Aufgabe()
    {
        var s = await SetupAsync();
        DayPlan(s, PlannerMode.Enforced, 0);
        var child = await TestApi.ChildAsync(factory, s.ChildId, ChildPin);

        var start = await child.PostAsJsonAsync($"/api/v1/student/study-plans/{s.PlanId}/positions/{s.PositionId}/tests", new { });

        Assert.True(start.IsSuccessStatusCode, await start.Content.ReadAsStringAsync());
        Assert.Equal(2, (await start.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("totalItems").GetInt32());
    }

    /// <summary>
    /// AK 2: the supervisor's position view shows the dose the play applies - under an enforced task with 0 new words "0 today from
    /// the task", in the single view and the list; under a shadow task the stored dose 2 and no task dose. Red when the view keeps
    /// showing the stored 2 while the play brings 0, or a shadow plan shows a task dose.
    /// </summary>
    [Theory]
    [InlineData("Enforced", 0, 0)]
    [InlineData("Shadow", 2, null)]
    public async Task Vater_Sieht_Die_Dosis_Des_Spiels(string mode, int inForce, int? taskToday)
    {
        var s = await SetupAsync();
        DayPlan(s, Enum.Parse<PlannerMode>(mode), 0);

        var single = await s.Father.GetFromJsonAsync<JsonElement>(s.PositionUrl);
        var listed = (await s.Father.GetFromJsonAsync<JsonElement>($"/api/v1/supervisor/study-plans/{s.PlanId}/positions"))
            .EnumerateArray().Single(p => p.GetProperty("id").GetInt32() == s.PositionId);

        foreach (var view in new[] { single, listed })
        {
            Assert.Equal(inForce, view.GetProperty("dailyDoseInForce").GetInt32());
            var task = view.GetProperty("taskNewWordsToday");
            Assert.Equal(taskToday, task.ValueKind == JsonValueKind.Null ? null : task.GetInt32());
        }
    }

    /// <summary>
    /// Review of B-1038 x B-1040: a second position of the same exercise met words 2 and 3. Under a task with 2 new words the round
    /// brings word 4, met nowhere, before word 2 - the planner counted only words met nowhere as new for a class test, so the
    /// order of the book would spend the day's words on known ones. Red when the round keeps the order of the book (0, 1, 2, 3).
    /// Without a task the order of the book stands (statement of intent: the stored dose was never part of the planner's count).
    /// </summary>
    [Theory]
    [InlineData(true, new[] { 0, 1, 2, 4 })]
    [InlineData(false, new[] { 0, 1, 2, 3 })]
    public async Task Aufgabe_Bringt_Zuerst_Die_Nirgends_Gesehenen_Woerter(bool task, int[] expected)
    {
        var s = await SetupAsync();
        Write(db =>
        {
            var main = db.PlanPositions.Single(p => p.Id == s.PositionId);
            var sister = new PlanPosition
            {
                StudyPlanId = s.PlanId,
                ExerciseId = main.ExerciseId,
                Order = main.Order + 1,
                Stage = main.Stage,
                Cadence = GoalCadence.Weekly,
                UseLeitner = true,
                CreatedAt = main.CreatedAt,
            };
            db.PlanPositions.Add(sister);
            db.SaveChanges();
            foreach (var i in new[] { 2, 3 })
                db.PositionItemProgress.Add(new PositionItemProgress
                {
                    PlanPositionId = sister.Id,
                    ExerciseId = main.ExerciseId,
                    ItemIndex = i,
                    Box = 2,
                    DueOn = Today.AddDays(3),
                    IntroducedAt = Today.AddDays(-2),
                    ImprintedAt = Today.AddDays(-2),
                });
        });
        if (task) DayPlan(s, PlannerMode.Enforced, 2);

        Assert.Equal(expected, await RoundAsync(s));
    }

    /// <summary>
    /// Review of B-1038: a cloze carries no new words - the planner gives its task 0 - and that 0 is no dose. Under an enforced
    /// task the round still brings the unplayed gaps. Red when the task's 0 holds back every gap never played (an empty round,
    /// a task that can never be met).
    /// </summary>
    [Fact]
    public async Task Lueckentext_Aufgabe_Haelt_Keine_Luecke_Zurueck()
    {
        var s = await SetupAsync();
        var subjectId = await TestApi.IdAsync(await s.Father.PostAsJsonAsync("/api/v1/creator/subjects",
            new { name = TestApi.UniqueName("Dosis-Cloze") }));
        var seriesId = await TestApi.IdAsync(await s.Father.PostAsJsonAsync("/api/v1/creator/textbook-series",
            new { name = TestApi.UniqueName("Dosis-Cloze-Reihe"), subjectId }));
        var unitId = await TestApi.IdAsync(await s.Father.PostAsJsonAsync($"/api/v1/creator/textbook-series/{seriesId}/units",
            new { label = "Unit 1", orderIndex = 1 }));
        var cloze = await TestApi.IdAsync(await s.Father.PostAsJsonAsync($"/api/v1/creator/textbook-series/{seriesId}/units/{unitId}/cloze", new
        {
            title = TestApi.UniqueName("Dosis-Lückentext"),
            orderIndex = 1,
            rewardPoints = 5,
            config = new
            {
                text = "A: {{1}}, how are you? B: I'm {{2}}.",
                gaps = new[]
                {
                    new { index = 1, answer = "Hello", alternatives = new[] { "Hi" } },
                    new { index = 2, answer = "fine", alternatives = new[] { "good" } },
                },
                wordBank = new[] { "Hello", "Hi", "fine", "good" },
            },
        }));
        int clozePosition = 0;
        Write(db =>
        {
            var pos = new PlanPosition
            {
                StudyPlanId = s.PlanId,
                ExerciseId = cloze,
                Order = 5,
                Stage = (int)TestStage.FreeText,
                Cadence = GoalCadence.Daily,
                UseLeitner = true,
                CreatedAt = Today.AddDays(-7).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
            };
            db.PlanPositions.Add(pos);
            db.SaveChanges();
            clozePosition = pos.Id;
        });
        DayPlan(s with { PositionId = clozePosition }, PlannerMode.Enforced, 0);

        Assert.Equal([0, 1], await RoundAsync(s with { PositionId = clozePosition }));
    }
}
