using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1203: the supervisor strikes a task of today's enforced plan the child has not started. Today is Monday 2026-11-30, noon (UTC
/// suite); Sunday is free. The child's planner is enforced since Thursday with 5 coins per missed task; its plan has two daily
/// positions A and B, and today's enforced plan holds a task on each. Each case names the change that turns it red.
/// </summary>
public class TagesplanEingriffeTests : IClassFixture<LerntageWebAppFactory>
{
    private static readonly DateOnly Today = new(2026, 11, 30);
    private static readonly DateOnly Saturday = Today.AddDays(-2);
    private static readonly DateOnly Thursday = Today.AddDays(-4);

    private readonly LerntageWebAppFactory factory;

    public TagesplanEingriffeTests(LerntageWebAppFactory factory)
    {
        this.factory = factory;
        factory.Clock.FreezeAt(new DateTimeOffset(2026, 11, 30, 12, 0, 0, TimeSpan.Zero));
    }

    private sealed record Setup(HttpClient Father, int ChildId, string Pin, int PlanId, int A, int B, int TaskA, int TaskB)
    {
        public string Strike(int taskId) => $"/api/v1/supervisor/children/{ChildId}/daily-tasks/{taskId}";
    }

    private async Task<Setup> SetupAsync(HttpClient? father = null)
    {
        father ??= await TestApi.AdultAsync(factory);
        var pin = "7" + Random.Shared.Next(100, 999);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Eingriff-Kind"), pin }));
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father);
        var (planId, a) = TestApi.SeedLeitnerPosition(factory, exerciseId, (int)TestStage.FreeText, childId: childId);
        var b = 0;
        int taskA = 0, taskB = 0;
        Write(db =>
        {
            var plan = db.StudyPlans.Single(p => p.Id == planId);
            plan.StartDate = Thursday;
            plan.EndDate = Today.AddDays(30);
            var first = db.PlanPositions.Single(p => p.Id == a);
            first.CreatedAt = Thursday.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            var second = new PlanPosition
            {
                StudyPlanId = planId,
                ExerciseId = exerciseId,
                Order = 1,
                Stage = first.Stage,
                Cadence = GoalCadence.Daily,
                UseLeitner = true,
                PointsGoalMet = 10,
                CreatedAt = first.CreatedAt,
            };
            db.PlanPositions.Add(second);
            var child = db.Children.Single(c => c.Id == childId);
            child.PlannerMode = PlannerMode.Enforced;
            child.PlannerSince = Thursday;
            child.PenaltyCoinsPerMissedTask = 5;
            (child.DailyTasksMin, child.DailyTasksMax, child.DailyNewWordsMin, child.DailyNewWordsMax) = (1, 4, 1, 4);
            db.SaveChanges();
            b = second.Id;
            var subjectId = plan.SubjectId;
            var today = new DailyPlan
            {
                ChildId = childId,
                Day = Today,
                Mode = PlannerMode.Enforced,
                NewWordsBudget = 2,
                CreatedAt = Today.ToDateTime(new TimeOnly(6, 0), DateTimeKind.Utc),
                Tasks =
                [
                    new DailyTask { PlanPositionId = a, ExerciseId = exerciseId, ExerciseTitle = "A", SubjectId = subjectId, Order = 1, Reason = "Test" },
                    new DailyTask { PlanPositionId = b, ExerciseId = exerciseId, ExerciseTitle = "B", SubjectId = subjectId, Order = 2, Reason = "Test" },
                ],
            };
            db.DailyPlans.Add(today);
            db.SaveChanges();
            (taskA, taskB) = (today.Tasks[0].Id, today.Tasks[1].Id);
        });
        return new Setup(father, childId, pin, planId, a, b, taskA, taskB);
    }

    private void Test(Setup s, int positionId, DateOnly day, bool passed = true)
    {
        var at = day.ToDateTime(new TimeOnly(10, 0), DateTimeKind.Utc);
        Write(db => db.TestAttempts.Add(new TestAttempt
        {
            StudyPlanId = s.PlanId,
            PlanPositionId = positionId,
            Day = day,
            StageValue = (int)TestStage.FreeText,
            Graded = true,
            StartedAt = at,
            CompletedAt = at,
            TotalItems = 2,
            CorrectItems = passed ? 2 : 0,
            ScorePercent = passed ? 100 : 0,
            Passed = passed,
        }));
    }

    private static async Task<JsonElement> TodayAsync(Setup s)
    {
        var res = await s.Father.GetAsync($"/api/v1/student/children/{s.ChildId}/today");
        Assert.True(res.IsSuccessStatusCode, $"{(int)res.StatusCode}: {await res.Content.ReadAsStringAsync()}");
        return await res.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static async Task<JsonElement> TaskAsync(Setup s, int taskId)
    {
        var plans = await s.Father.GetFromJsonAsync<JsonElement>($"/api/v1/supervisor/children/{s.ChildId}/daily-plans");
        return plans.EnumerateArray().SelectMany(p => p.GetProperty("tasks").EnumerateArray())
            .Single(t => t.GetProperty("id").GetInt32() == taskId);
    }

    private static bool Owes(JsonElement today, int positionId) =>
        today.GetProperty("positions").EnumerateArray().Single(p => p.GetProperty("positionId").GetInt32() == positionId)
            .GetProperty("owesDuty").GetBoolean();

    /// <summary>
    /// AK 1, 2, 3 (task), 6: an untouched task is strikable, the strike answers 204 and stamps it; the list shows it struck and no longer
    /// strikable. The day then owes only B: one goal, A no duty, and once B is met the chest opens. Red if the strike is not stamped,
    /// the list still offers it, or the duty calendar still reads the struck task (two goals, chest shut).
    /// </summary>
    [Fact]
    public async Task Unbegonnene_Aufgabe_wird_gestrichen_und_schuldet_nichts()
    {
        var s = await SetupAsync();
        Assert.True((await TaskAsync(s, s.TaskA)).GetProperty("strikable").GetBoolean());
        Assert.Equal(2, (await TodayAsync(s)).GetProperty("goalsTotal").GetInt32());

        Assert.Equal(HttpStatusCode.NoContent, (await s.Father.DeleteAsync(s.Strike(s.TaskA))).StatusCode);

        var task = await TaskAsync(s, s.TaskA);
        Assert.NotEqual(JsonValueKind.Null, task.GetProperty("struckAt").ValueKind);
        Assert.False(task.GetProperty("strikable").GetBoolean());
        Assert.True((await TaskAsync(s, s.TaskB)).GetProperty("strikable").GetBoolean());
        var today = await TodayAsync(s);
        Assert.Equal(1, today.GetProperty("goalsTotal").GetInt32());
        Assert.False(Owes(today, s.A));
        Assert.True(Owes(today, s.B));
        Assert.False(today.GetProperty("rewardsUnlocked").GetBoolean());

        Test(s, s.B, Today);
        Assert.True((await TodayAsync(s)).GetProperty("rewardsUnlocked").GetBoolean());
    }

    /// <summary>
    /// Review finding (AK 2, decision 4): with every task struck the day is judged like an enforced plan without tasks - it owes nothing.
    /// Red if the duty calendar falls back to the positions' cadence when no task is left (two daily duties).
    /// </summary>
    [Fact]
    public async Task Alle_Aufgaben_gestrichen_schuldet_der_Tag_nichts()
    {
        var s = await SetupAsync();
        Assert.Equal(HttpStatusCode.NoContent, (await s.Father.DeleteAsync(s.Strike(s.TaskA))).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await s.Father.DeleteAsync(s.Strike(s.TaskB))).StatusCode);

        var today = await TodayAsync(s);
        Assert.Equal(0, today.GetProperty("goalsTotal").GetInt32());
        Assert.False(Owes(today, s.A));
        Assert.False(Owes(today, s.B));
    }

    /// <summary>
    /// Review finding: the supervisor's own test preview at the position today (a BySupervisor attempt with its test answers) is not the
    /// child's start - the task stays strikable and is struck. Red if the started check counts supervisor attempts or test answers.
    /// </summary>
    [Fact]
    public async Task Testvorschau_des_Vaters_ist_kein_Beginn()
    {
        var s = await SetupAsync();
        var at = Today.ToDateTime(new TimeOnly(8, 0), DateTimeKind.Utc);
        Write(db =>
        {
            var exerciseId = TestApi.ExerciseOf(db, s.A);
            var item = db.ExerciseItems.Where(i => i.ExerciseId == exerciseId).OrderBy(i => i.OrderIndex).First();
            db.TestAttempts.Add(new TestAttempt
            {
                StudyPlanId = s.PlanId,
                PlanPositionId = s.A,
                Day = Today,
                StageValue = (int)TestStage.FreeText,
                StartedAt = at,
                CompletedAt = at,
                Graded = true,
                BySupervisor = true,
            });
            db.ItemReviewEvents.Add(new ItemReviewEvent
            {
                ChildId = s.ChildId,
                ItemId = item.Id,
                ExerciseId = exerciseId,
                VocabularyId = item.VocabularyId,
                PlanPositionId = s.A,
                Source = ItemReviewSource.Test,
                StageValue = (int)TestStage.FreeText,
                WasCorrect = true,
                Day = Today,
                At = at,
            });
        });

        Assert.True((await TaskAsync(s, s.TaskA)).GetProperty("strikable").GetBoolean());
        Assert.Equal(HttpStatusCode.NoContent, (await s.Father.DeleteAsync(s.Strike(s.TaskA))).StatusCode);
    }

    /// <summary>
    /// Review finding: a task of today's shadow plan owes nothing and would vanish when the planner is switched to enforced, so it is not
    /// strikable: 409 task_not_enforced, nothing stamped. Red if the mode check is missing in the strike or in the list.
    /// </summary>
    [Fact]
    public async Task Schattenaufgabe_ist_nicht_streichbar()
    {
        var s = await SetupAsync();
        Write(db => db.DailyPlans.Single(p => p.ChildId == s.ChildId && p.Day == Today).Mode = PlannerMode.Shadow);

        Assert.False((await TaskAsync(s, s.TaskA)).GetProperty("strikable").GetBoolean());
        await AssertCodeAsync(await s.Father.DeleteAsync(s.Strike(s.TaskA)), HttpStatusCode.Conflict, "task_not_enforced");
        Assert.Null(Read(db => db.DailyTasks.Single(t => t.Id == s.TaskA).StruckAt));
    }

    /// <summary>The ways the child can start a task today (B-644 decision 20).</summary>
    public enum Start { Answer, Session, Test, Tower, GoalMet }

    /// <summary>
    /// AK 1, 6: a task the child started today - an answer, a practice session, a test, a tower run at its position, or its goal met -
    /// is not strikable: the list says so and the strike answers 409 task_started and stamps nothing. B, untouched, stays strikable.
    /// Red if any of the five checks is missing (that kind of start would be strikable) or the refused strike leaves a stamp.
    /// </summary>
    [Theory]
    [InlineData(Start.Answer)]
    [InlineData(Start.Session)]
    [InlineData(Start.Test)]
    [InlineData(Start.Tower)]
    [InlineData(Start.GoalMet)]
    public async Task Begonnene_Aufgabe_bleibt(Start start)
    {
        var s = await SetupAsync();
        var at = Today.ToDateTime(new TimeOnly(9, 0), DateTimeKind.Utc);
        Write(db =>
        {
            var exerciseId = TestApi.ExerciseOf(db, s.A);
            switch (start)
            {
                case Start.Answer:
                    var item = db.ExerciseItems.Where(i => i.ExerciseId == exerciseId).OrderBy(i => i.OrderIndex).First();
                    db.ItemReviewEvents.Add(new ItemReviewEvent
                    {
                        ChildId = s.ChildId,
                        ItemId = item.Id,
                        ExerciseId = exerciseId,
                        VocabularyId = item.VocabularyId,
                        PlanPositionId = s.A,
                        Source = ItemReviewSource.Practice,
                        StageValue = (int)TestStage.FreeText,
                        WasCorrect = false,
                        Day = Today,
                        At = at,
                    });
                    break;
                case Start.Session:
                    db.PracticeSessions.Add(new PracticeSession { StudyPlanId = s.PlanId, PlanPositionId = s.A, Day = Today, StartedAt = at });
                    break;
                case Start.Test:
                    db.TestAttempts.Add(new TestAttempt
                    {
                        StudyPlanId = s.PlanId,
                        PlanPositionId = s.A,
                        Day = Today,
                        StageValue = (int)TestStage.FreeText,
                        StartedAt = at,
                    });
                    break;
                case Start.Tower:
                    db.TowerGameRuns.Add(new TowerGameRun { ChildId = s.ChildId, PlanPositionId = s.A, Day = Today, StartedAt = at, LastBeatAt = at });
                    break;
                case Start.GoalMet:
                    db.DailyTasks.Single(t => t.Id == s.TaskA).DoneAt = at;
                    break;
            }
        });

        Assert.False((await TaskAsync(s, s.TaskA)).GetProperty("strikable").GetBoolean());
        Assert.True((await TaskAsync(s, s.TaskB)).GetProperty("strikable").GetBoolean());
        await AssertCodeAsync(await s.Father.DeleteAsync(s.Strike(s.TaskA)), HttpStatusCode.Conflict, "task_started");
        Assert.Null(Read(db => db.DailyTasks.Single(t => t.Id == s.TaskA).StruckAt));
    }

    /// <summary>
    /// AK 1, 4: a task of another day answers 409 task_not_today, a struck one 409 task_struck, a task of another child 404; a
    /// creator-only account gets 403, a foreign supervisor 404, the child 403. Red if a guard or gate is missing.
    /// </summary>
    [Fact]
    public async Task Streichen_prueft_Tag_Zustand_Rolle_und_Eigentum()
    {
        var s = await SetupAsync();
        var sibling = await SetupAsync(s.Father);
        var saturdayTask = 0;
        Write(db =>
        {
            var plan = new DailyPlan
            {
                ChildId = s.ChildId,
                Day = Saturday,
                Mode = PlannerMode.Enforced,
                CreatedAt = DateTime.UtcNow,
                Tasks = [new DailyTask { PlanPositionId = s.A, ExerciseId = TestApi.ExerciseOf(db, s.A), ExerciseTitle = "A", Order = 1, Reason = "Test" }],
            };
            db.DailyPlans.Add(plan);
            db.SaveChanges();
            saturdayTask = plan.Tasks[0].Id;
        });
        var teacher = await TestApi.AdultAsync(factory, id: 2, pin: "9999");
        var stranger = await TestApi.AdultAsync(factory, id: 3, pin: "0001");
        var child = await TestApi.ChildAsync(factory, s.ChildId, s.Pin);

        Assert.Equal(HttpStatusCode.Forbidden, (await teacher.DeleteAsync(s.Strike(s.TaskA))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.DeleteAsync(s.Strike(s.TaskA))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await child.DeleteAsync(s.Strike(s.TaskA))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await s.Father.DeleteAsync(s.Strike(sibling.TaskA))).StatusCode);
        await AssertCodeAsync(await s.Father.DeleteAsync(s.Strike(saturdayTask)), HttpStatusCode.Conflict, "task_not_today");
        Assert.Null(Read(db => db.DailyTasks.Single(t => t.Id == sibling.TaskA).StruckAt));
        Assert.False((await TaskAsync(s, saturdayTask)).GetProperty("strikable").GetBoolean());

        Assert.Equal(HttpStatusCode.NoContent, (await s.Father.DeleteAsync(s.Strike(s.TaskA))).StatusCode);
        var first = Read(db => db.DailyTasks.Single(t => t.Id == s.TaskA).StruckAt);
        await AssertCodeAsync(await s.Father.DeleteAsync(s.Strike(s.TaskA)), HttpStatusCode.Conflict, "task_struck");
        Assert.Equal(first, Read(db => db.DailyTasks.Single(t => t.Id == s.TaskA).StruckAt));
    }

    /// <summary>
    /// AK 2, 5, 3 (evaluation): striking books nothing; on Tuesday the settlement charges the missed B (5 coins) but not the struck A,
    /// the planner does not bring A back as "left open", and Monday's evaluation counts 2 planned tasks and 1 struck. Red if the
    /// settlement or the planner reads struck tasks, or the evaluation does not count the intervention.
    /// </summary>
    [Fact]
    public async Task Gestrichene_Aufgabe_kostet_keinen_Malus_und_steht_in_der_Auswertung()
    {
        var s = await SetupAsync();
        var ledgerBefore = Read(db => db.ChildPointsEntries.Where(e => e.ChildId == s.ChildId).Select(e => new { e.Kind, e.Amount }).ToList());
        Assert.Equal(HttpStatusCode.NoContent, (await s.Father.DeleteAsync(s.Strike(s.TaskA))).StatusCode);
        Assert.Equal(ledgerBefore, Read(db => db.ChildPointsEntries.Where(e => e.ChildId == s.ChildId).Select(e => new { e.Kind, e.Amount }).ToList()));

        // The planner's "left open yesterday" reads the last learning day's unstamped tasks: Monday, from Tuesday on.
        factory.Clock.FreezeAt(new DateTimeOffset(2026, 12, 1, 7, 0, 0, TimeSpan.Zero));
        using (var scope = factory.Services.CreateScope())
            await scope.ServiceProvider.GetRequiredService<PositionProgressService>()
                .SettleClosedPeriodsAsync(s.ChildId, Today.AddDays(1), CancellationToken.None);

        var penalties = Read(db => db.DailyTaskPenalties.Where(p => p.DailyTask!.DailyPlan!.ChildId == s.ChildId)
            .Select(p => p.DailyTask!.PlanPositionId).ToList());
        Assert.Equal([s.B], penalties);
        Assert.Equal(-5, Read(db => db.ChildPointsEntries.Where(e => e.ChildId == s.ChildId && e.Kind == PointKind.GoalPenalty).Sum(e => e.Amount)));

        var tuesday = (await s.Father.GetFromJsonAsync<JsonElement>($"/api/v1/supervisor/children/{s.ChildId}/daily-plans"))
            .EnumerateArray().Single(p => p.GetProperty("day").GetString() == "2026-12-01");
        var reasons = tuesday.GetProperty("tasks").EnumerateArray()
            .ToDictionary(t => t.GetProperty("planPositionId").GetInt32(), t => t.GetProperty("reason").GetString()!);
        Assert.Contains("offen", reasons[s.B]);
        Assert.False(reasons.TryGetValue(s.A, out var reasonA) && reasonA.Contains("offen"), reasonA);

        var monday = (await s.Father.GetFromJsonAsync<JsonElement>(
                $"/api/v1/supervisor/children/{s.ChildId}/evaluations?from=2026-11-30&to=2026-11-30"))
            .EnumerateArray().Single(e => e.GetProperty("tasksPlanned").ValueKind != JsonValueKind.Null);
        Assert.Equal((2, 1), (monday.GetProperty("tasksPlanned").GetInt32(), monday.GetProperty("tasksStruck").GetInt32()));
    }

    /// <summary>
    /// B-1242: a task the child does not have - one of another own child, or an id that does not exist - answers 404 not_found with a
    /// sentence, like every other refusal of the strike. Red if the branch answers a bare NotFound() (no detail).
    /// </summary>
    [Fact]
    public async Task Streichen_einer_unbekannten_Aufgabe_nennt_den_Grund()
    {
        var s = await SetupAsync();
        var sibling = await SetupAsync(s.Father);

        foreach (var taskId in new[] { sibling.TaskA, int.MaxValue })
        {
            var res = await s.Father.DeleteAsync(s.Strike(taskId));
            var body = await res.Content.ReadFromJsonAsync<JsonElement>();
            Assert.True(res.StatusCode == HttpStatusCode.NotFound, $"{taskId}: {(int)res.StatusCode} {body}");
            Assert.Equal("not_found", body.GetProperty("code").GetString());
            Assert.Equal("Daily task not found.", body.TryGetProperty("detail", out var detail) ? detail.GetString() : null);
        }
    }

    private static async Task AssertCodeAsync(HttpResponseMessage res, HttpStatusCode status, string code)
    {
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(res.StatusCode == status, $"{(int)res.StatusCode}: {body}");
        Assert.Equal(code, body.GetProperty("code").GetString());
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
}
