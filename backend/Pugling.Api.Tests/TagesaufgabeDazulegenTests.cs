using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1204: the supervisor adds a position of an active plan to today's enforced plan as a task of their own. Today is Monday
/// 2026-11-30, noon (UTC suite); Sunday is free. The child's planner is enforced since Thursday with 5 coins per missed
/// task. Its plan has three daily positions on one two-word exercise: A (both words introduced and due), B (fresh, nothing introduced)
/// and C (free, no duty). Today's enforced plan holds the planner's task on A with a new-word ceiling of 2, none of it spent. Each case
/// names the change that turns it red.
/// </summary>
public class TagesaufgabeDazulegenTests : IClassFixture<LerntageWebAppFactory>
{
    private static readonly DateOnly Today = new(2026, 11, 30);
    private static readonly DateOnly Thursday = Today.AddDays(-4);

    private readonly LerntageWebAppFactory factory;

    public TagesaufgabeDazulegenTests(LerntageWebAppFactory factory)
    {
        this.factory = factory;
        factory.Clock.FreezeAt(new DateTimeOffset(2026, 11, 30, 12, 0, 0, TimeSpan.Zero));
    }

    private sealed record Setup(HttpClient Father, int ChildId, string Pin, int PlanId, int A, int B, int C, int TaskA, int DayPlanId)
    {
        public string Tasks => $"/api/v1/supervisor/children/{ChildId}/daily-tasks";
        public string Candidates => $"{Tasks}/candidates";
    }

    private async Task<Setup> SetupAsync(HttpClient? father = null)
    {
        father ??= await TestApi.AdultAsync(factory);
        var pin = "7" + Random.Shared.Next(100, 999);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Dazu-Kind"), pin }));
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father);
        var (planId, a) = TestApi.SeedLeitnerPosition(factory, exerciseId, (int)TestStage.FreeText, childId: childId);
        int b = 0, c = 0, taskA = 0, dayPlanId = 0;
        Write(db =>
        {
            var plan = db.StudyPlans.Single(p => p.Id == planId);
            plan.StartDate = Thursday;
            plan.EndDate = Today.AddDays(30);
            var first = db.PlanPositions.Single(p => p.Id == a);
            first.CreatedAt = Thursday.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            PlanPosition Position(int order, GoalCadence cadence) => new()
            {
                StudyPlanId = planId,
                ExerciseId = exerciseId,
                Order = order,
                Stage = first.Stage,
                Cadence = cadence,
                UseLeitner = true,
                PointsGoalMet = 10,
                CreatedAt = first.CreatedAt,
            };
            var second = Position(1, GoalCadence.Daily);
            var free = Position(2, GoalCadence.None);
            db.PlanPositions.AddRange(second, free);
            var child = db.Children.Single(ch => ch.Id == childId);
            child.PlannerMode = PlannerMode.Enforced;
            child.PlannerSince = Thursday;
            child.PenaltyCoinsPerMissedTask = 5;
            (child.DailyTasksMin, child.DailyTasksMax, child.DailyNewWordsMin, child.DailyNewWordsMax) = (1, 4, 1, 4);
            db.SaveChanges();
            (b, c) = (second.Id, free.Id);
            var today = new DailyPlan
            {
                ChildId = childId,
                Day = Today,
                Mode = PlannerMode.Enforced,
                NewWordsBudget = 2,
                CreatedAt = Today.ToDateTime(new TimeOnly(6, 0), DateTimeKind.Utc),
                Tasks = [new DailyTask { PlanPositionId = a, ExerciseId = exerciseId, ExerciseTitle = "A", SubjectId = plan.SubjectId, Order = 1, DueReviews = 2, Reason = "Test" }],
            };
            db.DailyPlans.Add(today);
            db.SaveChanges();
            (taskA, dayPlanId) = (today.Tasks[0].Id, today.Id);
        });
        return new Setup(father, childId, pin, planId, a, b, c, taskA, dayPlanId);
    }

    private static Task<HttpResponseMessage> AddAsync(Setup s, int positionId, HttpClient? as_ = null) =>
        (as_ ?? s.Father).PostAsJsonAsync(s.Tasks, new { planPositionId = positionId });

    private static async Task<JsonElement> CreatedAsync(HttpResponseMessage res)
    {
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(res.StatusCode == HttpStatusCode.Created, $"{(int)res.StatusCode}: {body}");
        return body;
    }

    private static async Task<JsonElement> TodayAsync(Setup s, HttpClient? as_ = null)
    {
        var res = await (as_ ?? s.Father).GetAsync($"/api/v1/student/children/{s.ChildId}/today");
        Assert.True(res.IsSuccessStatusCode, $"{(int)res.StatusCode}: {await res.Content.ReadAsStringAsync()}");
        return await res.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static async Task<List<JsonElement>> TodayTasksAsync(Setup s, HttpClient? as_ = null)
    {
        var plans = await (as_ ?? s.Father).GetFromJsonAsync<JsonElement>($"/api/v1/supervisor/children/{s.ChildId}/daily-plans");
        return [.. plans.EnumerateArray().Single(p => p.GetProperty("day").GetString() == "2026-11-30").GetProperty("tasks").EnumerateArray()];
    }

    private static JsonElement Candidate(JsonElement candidates, int positionId) =>
        candidates.GetProperty("positions").EnumerateArray().Single(p => p.GetProperty("planPositionId").GetInt32() == positionId);

    /// <summary>
    /// AK 1, 4, 6: adding B answers 201 with a task at the end of the list (order 2), the planner's dose - B has nothing due, two new
    /// words, the full rest of the ceiling - and the adult who added it; the supervisor's list reads it "by you" and the day owes two
    /// goals. The child's day names the adult in B's reason. Red if the route is missing, the task is not appended, the dose ignores
    /// the ceiling's rest, the adult is not stored, or the child's reason does not name them.
    /// </summary>
    [Fact]
    public async Task Vater_legt_Position_dazu_und_sie_steht_am_Ende()
    {
        var s = await SetupAsync();
        Assert.Equal(1, (await TodayAsync(s)).GetProperty("goalsTotal").GetInt32());

        var task = await CreatedAsync(await AddAsync(s, s.B));
        Assert.Equal((s.B, 2, 0, 2), (task.GetProperty("planPositionId").GetInt32(), task.GetProperty("order").GetInt32(),
            task.GetProperty("dueReviews").GetInt32(), task.GetProperty("newWords").GetInt32()));
        Assert.True(task.GetProperty("addedByYou").GetBoolean());
        Assert.True(task.GetProperty("strikable").GetBoolean());
        Assert.Equal(1, task.GetProperty("addedByAdultId").GetInt32());
        var adultName = Read(db => db.Adults.Single(a => a.Id == 1).Name);
        Assert.Equal(adultName, task.GetProperty("addedByName").GetString());
        Assert.StartsWith($"Von {adultName} dazugelegt", task.GetProperty("reason").GetString());

        var listed = (await TodayTasksAsync(s)).Single(t => t.GetProperty("id").GetInt32() == task.GetProperty("id").GetInt32());
        Assert.True(listed.GetProperty("addedByYou").GetBoolean());
        var planner = (await TodayTasksAsync(s)).Single(t => t.GetProperty("id").GetInt32() == s.TaskA);
        Assert.Equal(JsonValueKind.Null, planner.GetProperty("addedByAdultId").ValueKind);

        var child = await TestApi.ChildAsync(factory, s.ChildId, s.Pin);
        var today = await TodayAsync(s, child);
        Assert.Equal(2, today.GetProperty("goalsTotal").GetInt32());
        var reasonB = today.GetProperty("positions").EnumerateArray().Single(p => p.GetProperty("positionId").GetInt32() == s.B)
            .GetProperty("taskReason").GetString();
        Assert.StartsWith($"Von {adultName} dazugelegt", reasonB);
    }

    /// <summary>
    /// AK 4: the new words come only from what the ceiling leaves after the tasks in force. With 1 of 2 spent B gets 1; with both spent
    /// B (fresh, nothing due) has nothing to do - 409 task_has_nothing_to_do, no row; once one of B's two words is introduced and due,
    /// B is added with that 1 review and 0 new words although its other word is still new ("budget used up, reviews only"). Red if the
    /// rest is not subtracted (here: 1 new word), the empty task is stored, or due reviews are capped by the ceiling.
    /// </summary>
    [Fact]
    public async Task Neue_Woerter_nur_aus_dem_Rest_der_Obergrenze()
    {
        var s = await SetupAsync();
        Write(db => db.DailyTasks.Single(t => t.Id == s.TaskA).NewWords = 1);
        var one = await CreatedAsync(await AddAsync(s, s.B));
        Assert.Equal(1, one.GetProperty("newWords").GetInt32());

        var full = await SetupAsync(s.Father);
        Write(db => db.DailyTasks.Single(t => t.Id == full.TaskA).NewWords = 2);
        await AssertCodeAsync(await AddAsync(full, full.B), HttpStatusCode.Conflict, "task_has_nothing_to_do");
        Assert.Equal(1, Read(db => db.DailyTasks.Count(t => t.DailyPlanId == full.DayPlanId)));

        // One of B's two words met yesterday and due today; the other stays new, so only the used-up ceiling keeps it out.
        Write(db => db.PositionItemProgress.Add(new PositionItemProgress
        {
            PlanPositionId = full.B,
            ExerciseId = TestApi.ExerciseOf(db, full.B),
            ItemIndex = 0,
            IntroducedAt = Today.AddDays(-1),
            ImprintedAt = Today.AddDays(-1),
            Box = TestApi.ClimbedBox,
        }));
        var reviews = await CreatedAsync(await AddAsync(full, full.B));
        Assert.Equal((1, 0), (reviews.GetProperty("dueReviews").GetInt32(), reviews.GetProperty("newWords").GetInt32()));
    }

    /// <summary>
    /// AK 3: a position with a task in force today answers 409 task_exists_for_position. Struck, the position takes a new task - a
    /// second row beside the struck one, which stays unchanged. Red if the check counts struck tasks, misses the planner's task, or
    /// the add touches the struck row.
    /// </summary>
    [Fact]
    public async Task Gueltige_Aufgabe_sperrt_die_Position_gestrichene_nicht()
    {
        var s = await SetupAsync();
        await AssertCodeAsync(await AddAsync(s, s.A), HttpStatusCode.Conflict, "task_exists_for_position");

        Assert.Equal(HttpStatusCode.NoContent, (await s.Father.DeleteAsync($"{s.Tasks}/{s.TaskA}")).StatusCode);
        var struck = Read(db => db.DailyTasks.Single(t => t.Id == s.TaskA));
        var added = await CreatedAsync(await AddAsync(s, s.A));
        Assert.Equal((s.A, 2), (added.GetProperty("planPositionId").GetInt32(), added.GetProperty("order").GetInt32()));
        var after = Read(db => db.DailyTasks.Single(t => t.Id == s.TaskA));
        Assert.Equal((struck.StruckAt, struck.Order, struck.Reason, struck.AddedByAdultId), (after.StruckAt, after.Order, after.Reason, after.AddedByAdultId));
        Assert.Equal(2, Read(db => db.DailyTasks.Count(t => t.DailyPlanId == s.DayPlanId && t.PlanPositionId == s.A)));

        await AssertCodeAsync(await AddAsync(s, s.A), HttpStatusCode.Conflict, "task_exists_for_position");
    }

    /// <summary>
    /// Risk "double tap": two adds of B at once leave exactly one task in force on B - one 201, one 409 task_exists_for_position,
    /// never a 500. Red if the check runs before the write lock (both pass and two rows stand).
    /// </summary>
    [Fact]
    public async Task Doppeltipp_legt_genau_eine_Aufgabe_an()
    {
        for (var round = 0; round < 5; round++)
        {
            var s = await SetupAsync();
            var other = await TestApi.AdultAsync(factory);
            var results = await Task.WhenAll(AddAsync(s, s.B), AddAsync(s, s.B, other));
            var codes = results.Select(r => r.StatusCode).OrderBy(c => c).ToList();
            Assert.Equal([HttpStatusCode.Created, HttpStatusCode.Conflict], codes);
            Assert.Equal(1, Read(db => db.DailyTasks.Count(t => t.DailyPlanId == s.DayPlanId && t.PlanPositionId == s.B)));
        }
    }

    /// <summary>
    /// AK 2: a shadow plan answers 409 task_not_enforced for the add and the preview, as does a day without a plan; a position of an
    /// inactive plan or of a sibling answers 404, a free position of an active plan 400 validation_error. Creator-only 403, a foreign
    /// supervisor 404, the child 403. Nothing is stored. Red if a guard or gate is missing.
    /// </summary>
    [Fact]
    public async Task Dazulegen_prueft_Plan_Position_Rolle_und_Eigentum()
    {
        var s = await SetupAsync();
        var sibling = await SetupAsync(s.Father);
        var teacher = await TestApi.AdultAsync(factory, id: 2, pin: "9999");
        var stranger = await TestApi.AdultAsync(factory, id: 3, pin: "0001");
        var child = await TestApi.ChildAsync(factory, s.ChildId, s.Pin);

        Assert.Equal(HttpStatusCode.Forbidden, (await AddAsync(s, s.B, teacher)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await AddAsync(s, s.B, stranger)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await AddAsync(s, s.B, child)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await child.GetAsync(s.Candidates)).StatusCode);
        await AssertCodeAsync(await AddAsync(s, sibling.B), HttpStatusCode.NotFound, "not_found");
        await AssertCodeAsync(await AddAsync(s, s.C), HttpStatusCode.BadRequest, "validation_error");

        Write(db => db.StudyPlans.Single(p => p.Id == sibling.PlanId).Active = false);
        await AssertCodeAsync(await AddAsync(sibling, sibling.B), HttpStatusCode.NotFound, "not_found");

        Write(db => db.DailyPlans.Single(p => p.Id == s.DayPlanId).Mode = PlannerMode.Shadow);
        await AssertCodeAsync(await AddAsync(s, s.B), HttpStatusCode.Conflict, "task_not_enforced");
        await AssertCodeAsync(await s.Father.GetAsync(s.Candidates), HttpStatusCode.Conflict, "task_not_enforced");

        Write(db => db.DailyPlans.Remove(db.DailyPlans.Single(p => p.Id == s.DayPlanId)));
        Write(db => db.Children.Single(c => c.Id == s.ChildId).PlannerMode = PlannerMode.Off);
        await AssertCodeAsync(await AddAsync(s, s.B), HttpStatusCode.Conflict, "task_not_enforced");
        Assert.Equal(0, Read(db => db.DailyTasks.Count(t => t.AddedByAdultId != null
            && (t.DailyPlan!.ChildId == s.ChildId || t.DailyPlan.ChildId == sibling.ChildId))));
    }

    /// <summary>
    /// AK 5, decision 7: the preview lists the positions owing a duty today with the dose each would get and whether it is selectable:
    /// A blocked by its task, B selectable with 2 new words, C (free) absent; at noon no confirmation and 12 hours left, with 5 coins
    /// per missed task. Once B is added it reads blocked and the rest of the ceiling is 0. At 6:30 p.m. the preview asks to confirm, 6
    /// hours left (rounded up). The suite's learning day runs on the UTC calendar; the hour comes from <c>LearningDay.LocalNow</c>,
    /// whose German zone <c>TagesbegriffTests</c> checks. Red if the preview misses the rest of the ceiling, the blocking task or the
    /// late hour.
    /// </summary>
    [Fact]
    public async Task Vorschau_zeigt_Dosis_Sperre_und_Spaetwarnung()
    {
        var s = await SetupAsync();
        var preview = await s.Father.GetFromJsonAsync<JsonElement>(s.Candidates);
        Assert.Equal((2, false, 12, 5), (preview.GetProperty("newWordsLeft").GetInt32(), preview.GetProperty("confirmLate").GetBoolean(),
            preview.GetProperty("hoursLeft").GetInt32(), preview.GetProperty("penaltyCoins").GetInt32()));
        var a = Candidate(preview, s.A);
        Assert.Equal((false, "task_exists_for_position", 2), (a.GetProperty("selectable").GetBoolean(), a.GetProperty("blocked").GetString(),
            a.GetProperty("dueReviews").GetInt32()));
        var b = Candidate(preview, s.B);
        Assert.Equal((true, JsonValueKind.Null, 2), (b.GetProperty("selectable").GetBoolean(), b.GetProperty("blocked").ValueKind,
            b.GetProperty("newWords").GetInt32()));
        Assert.DoesNotContain(preview.GetProperty("positions").EnumerateArray(), p => p.GetProperty("planPositionId").GetInt32() == s.C);

        await CreatedAsync(await AddAsync(s, s.B));
        factory.Clock.FreezeAt(new DateTimeOffset(2026, 11, 30, 18, 30, 0, TimeSpan.Zero));
        var late = await s.Father.GetFromJsonAsync<JsonElement>(s.Candidates);
        Assert.Equal((0, true, 6), (late.GetProperty("newWordsLeft").GetInt32(), late.GetProperty("confirmLate").GetBoolean(),
            late.GetProperty("hoursLeft").GetInt32()));
        Assert.Equal("task_exists_for_position", Candidate(late, s.B).GetProperty("blocked").GetString());
    }

    /// <summary>
    /// AK 7: the added task is an ordinary task. Left open, Tuesday's settlement charges it 5 coins like the planner's open task on A;
    /// met (a passed test on B), it is stamped done and costs nothing; added on another child it can be struck (204) and then costs
    /// nothing. Red if the settlement, the done stamp or the strike skip tasks a supervisor added.
    /// </summary>
    [Fact]
    public async Task Vater_Aufgabe_kostet_Malus_wird_erledigt_und_ist_streichbar()
    {
        var open = await SetupAsync();
        var openTask = (await CreatedAsync(await AddAsync(open, open.B))).GetProperty("id").GetInt32();
        var met = await SetupAsync(open.Father);
        var metTask = (await CreatedAsync(await AddAsync(met, met.B))).GetProperty("id").GetInt32();
        var struck = await SetupAsync(open.Father);
        var struckTask = (await CreatedAsync(await AddAsync(struck, struck.B))).GetProperty("id").GetInt32();
        Assert.Equal(HttpStatusCode.NoContent, (await struck.Father.DeleteAsync($"{struck.Tasks}/{struckTask}")).StatusCode);

        var at = Today.ToDateTime(new TimeOnly(10, 0), DateTimeKind.Utc);
        Write(db => db.TestAttempts.Add(new TestAttempt
        {
            StudyPlanId = met.PlanId,
            PlanPositionId = met.B,
            Day = Today,
            StageValue = (int)TestStage.FreeText,
            Graded = true,
            StartedAt = at,
            CompletedAt = at,
            TotalItems = 2,
            CorrectItems = 2,
            ScorePercent = 100,
            Passed = true,
        }));
        using (var scope = factory.Services.CreateScope())
        {
            var progress = scope.ServiceProvider.GetRequiredService<PositionProgressService>();
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            await progress.EvaluateAndAwardAsync(db.StudyPlans.Single(p => p.Id == met.PlanId), Today, CancellationToken.None);
        }
        Assert.NotNull(Read(db => db.DailyTasks.Single(t => t.Id == metTask).DoneAt));

        factory.Clock.FreezeAt(new DateTimeOffset(2026, 12, 1, 7, 0, 0, TimeSpan.Zero));
        using (var scope = factory.Services.CreateScope())
        {
            var progress = scope.ServiceProvider.GetRequiredService<PositionProgressService>();
            foreach (var childId in new[] { open.ChildId, met.ChildId, struck.ChildId })
                await progress.SettleClosedPeriodsAsync(childId, Today.AddDays(1), CancellationToken.None);
        }

        var charged = Read(db => db.DailyTaskPenalties.Select(p => p.DailyTaskId).ToHashSet());
        Assert.Contains(openTask, charged);
        Assert.Contains(open.TaskA, charged);
        Assert.DoesNotContain(metTask, charged);
        Assert.DoesNotContain(struckTask, charged);
        Assert.Equal(-10, Read(db => db.ChildPointsEntries.Where(e => e.ChildId == open.ChildId && e.Kind == PointKind.GoalPenalty).Sum(e => e.Amount)));
    }

    /// <summary>
    /// B-1820: adding follows the planner's rule - only a cold position (words to learn, none introduced, no new word left) is
    /// refused. With the ceiling used up, an arithmetic position D (no words at all) and B with both words introduced and not due
    /// (nothing new, nothing due) are both selectable and added with an empty dose, while a fresh B is still refused. The empty
    /// task is meetable: D, passed in a test, is stamped done and costs nothing; the known B, left open, costs the penalty. Red if
    /// the add keeps the old "neither reviews nor new words" refusal (D and the known B answer 409), or refuses nothing (the fresh
    /// B is stored); the settlement lines guard against a goal rule that needs reviews or new words, or a settlement that skips
    /// empty-dose tasks.
    /// </summary>
    [Fact]
    public async Task Position_ohne_Woerter_und_bekannte_Woerter_lassen_sich_dazulegen()
    {
        var s = await SetupAsync();
        var (_, _, arithmeticId) = await TestApi.CreateArithmeticExerciseAsync(s.Father);
        var d = 0;
        Write(db =>
        {
            db.DailyTasks.Single(t => t.Id == s.TaskA).NewWords = 2;
            var position = new PlanPosition
            {
                StudyPlanId = s.PlanId,
                ExerciseId = arithmeticId,
                Order = 3,
                Cadence = GoalCadence.Daily,
                PointsGoalMet = 10,
                CreatedAt = Thursday.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
            };
            db.PlanPositions.Add(position);
            db.SaveChanges();
            d = position.Id;
        });

        var preview = await s.Father.GetFromJsonAsync<JsonElement>(s.Candidates);
        var dCandidate = Candidate(preview, d);
        Assert.Equal((true, 0, 0), (dCandidate.GetProperty("selectable").GetBoolean(), dCandidate.GetProperty("dueReviews").GetInt32(),
            dCandidate.GetProperty("newWords").GetInt32()));
        Assert.Equal("task_has_nothing_to_do", Candidate(preview, s.B).GetProperty("blocked").GetString());
        await AssertCodeAsync(await AddAsync(s, s.B), HttpStatusCode.Conflict, "task_has_nothing_to_do");

        var adultName = Read(db => db.Adults.Single(a => a.Id == 1).Name);
        var added = await CreatedAsync(await AddAsync(s, d));
        Assert.Equal((0, 0, $"Von {adultName} dazugelegt"), (added.GetProperty("dueReviews").GetInt32(),
            added.GetProperty("newWords").GetInt32(), added.GetProperty("reason").GetString()));

        // Both of B's words met earlier and due only on Thursday: nothing new, nothing due, but a round to play.
        Write(db => db.PositionItemProgress.AddRange(Enumerable.Range(0, 2).Select(i => new PositionItemProgress
        {
            PlanPositionId = s.B,
            ExerciseId = TestApi.ExerciseOf(db, s.B),
            ItemIndex = i,
            IntroducedAt = Today.AddDays(-3),
            ImprintedAt = Today.AddDays(-3),
            Box = TestApi.ClimbedBox,
            DueOn = Today.AddDays(3),
        })));
        var known = await CreatedAsync(await AddAsync(s, s.B));
        Assert.Equal((0, 0), (known.GetProperty("dueReviews").GetInt32(), known.GetProperty("newWords").GetInt32()));

        var at = Today.ToDateTime(new TimeOnly(15, 0), DateTimeKind.Utc);
        Write(db => db.TestAttempts.Add(new TestAttempt
        {
            StudyPlanId = s.PlanId,
            PlanPositionId = d,
            Day = Today,
            Graded = true,
            StartedAt = at,
            CompletedAt = at,
            TotalItems = 1,
            CorrectItems = 1,
            ScorePercent = 100,
            Passed = true,
        }));
        using (var scope = factory.Services.CreateScope())
        {
            var progress = scope.ServiceProvider.GetRequiredService<PositionProgressService>();
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            await progress.EvaluateAndAwardAsync(db.StudyPlans.Single(p => p.Id == s.PlanId), Today, CancellationToken.None);
        }
        var addedId = added.GetProperty("id").GetInt32();
        Assert.NotNull(Read(db => db.DailyTasks.Single(t => t.Id == addedId).DoneAt));

        factory.Clock.FreezeAt(new DateTimeOffset(2026, 12, 1, 7, 0, 0, TimeSpan.Zero));
        using (var scope = factory.Services.CreateScope())
            await scope.ServiceProvider.GetRequiredService<PositionProgressService>()
                .SettleClosedPeriodsAsync(s.ChildId, Today.AddDays(1), CancellationToken.None);
        var charged = Read(db => db.DailyTaskPenalties.Select(p => p.DailyTaskId).ToHashSet());
        Assert.DoesNotContain(addedId, charged);
        Assert.Contains(known.GetProperty("id").GetInt32(), charged);
    }

    /// <summary>
    /// AK 6: a second supervisor of the child reads the first one's task with their name, not "by you", and the first one reads their
    /// own as "by you". Red if <c>addedByYou</c> is not computed per reader or the name is missing.
    /// </summary>
    [Fact]
    public async Task Zweiter_Betreuer_sieht_den_Namen_des_ersten()
    {
        var s = await SetupAsync();
        var motherPin = "8" + Random.Shared.Next(100, 999);
        var motherName = TestApi.UniqueName("Mama");
        var motherId = await TestApi.IdAsync(await s.Father.PostAsJsonAsync("/api/v1/supervisor/adults", new { name = motherName, pin = motherPin }));
        var mother = await TestApi.AdultAsync(factory, motherId, motherPin);
        Assert.True((await s.Father.PostAsJsonAsync($"/api/v1/supervisor/children/{s.ChildId}/supervisors",
            new { supervisorId = motherId, relation = "Mother" })).IsSuccessStatusCode);

        var added = await CreatedAsync(await AddAsync(s, s.B, mother));
        Assert.Equal(motherName, added.GetProperty("addedByName").GetString());
        var id = added.GetProperty("id").GetInt32();

        var asFather = (await TodayTasksAsync(s)).Single(t => t.GetProperty("id").GetInt32() == id);
        Assert.Equal((motherId, motherName, false), (asFather.GetProperty("addedByAdultId").GetInt32(),
            asFather.GetProperty("addedByName").GetString(), asFather.GetProperty("addedByYou").GetBoolean()));
        var asMother = (await TodayTasksAsync(s, mother)).Single(t => t.GetProperty("id").GetInt32() == id);
        Assert.True(asMother.GetProperty("addedByYou").GetBoolean());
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
