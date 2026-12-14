using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// B-737: the cutoff day resets a child's learning state and study plans and switches its planner to enforced in one transaction.
/// Today is Monday 2026-11-30, 12:00 (UTC suite); Sunday is free. A child in shadow mode has one plan of one position, passed tests
/// on Saturday and today (streak 2), a word's learning state and history, a practice session, a day evaluation, a shadow plan, and
/// everything it earned: ledger, skins, a purchase, inventory, a daily box, a finished mixed review (an open one too). A sibling with the same father keeps everything. Each
/// case names the change that turns it red.
/// </summary>
public class StichtagTests : IClassFixture<LerntageWebAppFactory>
{
    private static readonly DateOnly Today = new(2026, 11, 30);
    private static readonly DateOnly Saturday = Today.AddDays(-2);
    private static readonly DateOnly Thursday = Today.AddDays(-4);

    private readonly LerntageWebAppFactory factory;

    public StichtagTests(LerntageWebAppFactory factory)
    {
        this.factory = factory;
        factory.Clock.FreezeAt(new DateTimeOffset(2026, 11, 30, 12, 0, 0, TimeSpan.Zero));
    }

    private sealed record Child(int Id, string Name, string Pin, int PlanId, int PositionId)
    {
        public string Cutoff => $"/api/v1/supervisor/children/{Id}/planner/cutoff";
    }

    private async Task<Child> SetupAsync(HttpClient father, bool limits = true, bool shadow = true)
    {
        var name = TestApi.UniqueName("Stichtag-Kind");
        var pin = "7" + Random.Shared.Next(100, 999);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children", new { name, pin }));
        if (limits)
        {
            var res = await father.PatchAsJsonAsync($"/api/v1/supervisor/children/{childId}", new
            {
                dailyTasksMin = 1,
                dailyTasksMax = 4,
                dailyNewWordsMin = 2,
                dailyNewWordsMax = 6,
                plannerMode = shadow ? "Shadow" : "Off",
            });
            Assert.True(res.IsSuccessStatusCode, await res.Content.ReadAsStringAsync());
        }
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father, ("one", "eins"), ("two", "zwei"));
        var (planId, positionId) = TestApi.SeedLeitnerPosition(factory, exerciseId, (int)TestStage.FreeText, childId: childId);
        var subjectId = await TestApi.DefaultSubjectIdAsync(father);
        Write(db =>
        {
            var plan = db.StudyPlans.Single(p => p.Id == planId);
            plan.StartDate = Thursday;
            plan.EndDate = Today.AddDays(30);
            db.PlanPositions.Single(p => p.Id == positionId).CreatedAt = Thursday.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            foreach (var day in new[] { Thursday, Saturday, Today }) db.TestAttempts.Add(Attempt(planId, positionId, day, day != Thursday));

            var item = db.ExerciseItems.Where(i => i.ExerciseId == exerciseId).OrderBy(i => i.OrderIndex).First();
            db.ItemProgress.Add(new ItemProgress
            {
                ChildId = childId,
                ItemId = item.Id,
                ExerciseId = exerciseId,
                VocabularyId = item.VocabularyId,
                Box = 4,
            });
            db.ItemReviewEvents.Add(new ItemReviewEvent
            {
                ChildId = childId,
                ItemId = item.Id,
                ExerciseId = exerciseId,
                VocabularyId = item.VocabularyId,
                PlanPositionId = positionId,
                Source = ItemReviewSource.Practice,
                StageValue = (int)TestStage.FreeText,
                WasCorrect = true,
                Day = Saturday,
                At = Saturday.ToDateTime(new TimeOnly(15, 0), DateTimeKind.Utc),
            });
            db.PracticeSessions.Add(new PracticeSession { StudyPlanId = planId, PlanPositionId = positionId, Day = Saturday });
            db.DailyEvaluations.Add(new DailyEvaluation { ChildId = childId, Day = Saturday, NewWords = 2 });

            // What the child earned and what the supervisor entered outside the plans.
            db.ChildPointsEntries.Add(new ChildPointsEntry
            {
                ChildId = childId,
                Amount = 50,
                Kind = PointKind.Manual,
                Reason = "Geschenk",
                CreatedAt = DateTime.UtcNow,
            });
            db.Children.Single(c => c.Id == childId).OwnedSkins = [SkinCatalog.Default, "ninja"];
            db.ShopPurchases.Add(new ShopPurchase { ChildId = childId, SupervisorId = 1, ArticleNumber = "A-1", Title = "Kino", CoinPrice = 10 });
            db.ChildInventories.Add(new ChildInventory { ChildId = childId, SupervisorId = 1, ArticleNumber = "A-1", ArticleTitle = "Kino", Quantity = 1 });
            db.DailyBoxClaims.Add(new DailyBoxClaim { ChildId = childId, Day = Saturday, CoinsAwarded = 3, StreakAtClaim = 1 });
            db.MixedReviewRuns.Add(new MixedReviewRun { ChildId = childId, Day = Saturday, StartedAt = DateTime.UtcNow, CompletedAt = DateTime.UtcNow, CoinsAwarded = 4 });
            db.MixedReviewRuns.Add(new MixedReviewRun { ChildId = childId, Day = Today, StartedAt = DateTime.UtcNow });
            // A shadow plan of an earlier day (today's comes from the supervisor's look below) and a tower run on the position.
            db.DailyPlans.Add(new DailyPlan { ChildId = childId, Day = Saturday, Mode = PlannerMode.Shadow, CreatedAt = DateTime.UtcNow });
            db.TowerGameRuns.Add(new TowerGameRun
            {
                ChildId = childId,
                PlanPositionId = positionId,
                Day = Saturday,
                StartedAt = DateTime.UtcNow,
                LastBeatAt = DateTime.UtcNow,
                PlayedSeconds = 300,
                Trophies = 2,
            });
            db.Klassenarbeiten.Add(new Klassenarbeit { ChildId = childId, Title = "Vokabeltest", ScheduledDate = Today.AddDays(7) });
            db.TimetableEntries.Add(new TimetableEntry { ChildId = childId, SubjectId = subjectId, DayOfWeek = DayOfWeek.Tuesday });
            db.ExerciseFeedbacks.Add(new ExerciseFeedback
            {
                ChildId = childId,
                PlanPositionId = positionId,
                ExerciseId = exerciseId,
                Reason = FeedbackReason.TooHard,
                CreatedAt = DateTime.UtcNow,
                LastReportedAt = DateTime.UtcNow,
            });
            var account = db.AccountProfiles.Where(p => p.ChildId == childId).Select(p => p.AccountId).Single();
            db.Remarks.Add(new Remark
            {
                Text = "Hier hakt es",
                AccountId = account,
                AuthorRole = ProfileRole.Student,
                ChildId = childId,
                StudyPlanId = planId,
                PlanPositionId = positionId,
                ExerciseId = exerciseId,
            });
        });
        // The supervisor's look makes today's shadow plan.
        if (limits && shadow) (await father.GetAsync($"/api/v1/supervisor/children/{childId}/daily-plans")).EnsureSuccessStatusCode();
        return new Child(childId, name, pin, planId, positionId);
    }

    private static TestAttempt Attempt(int planId, int positionId, DateOnly day, bool passed)
    {
        var at = day.ToDateTime(new TimeOnly(10, 0), DateTimeKind.Utc);
        return new TestAttempt
        {
            StudyPlanId = planId,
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
        };
    }

    /// <summary>Every count the cutoff must clear or keep, per child.</summary>
    private sealed record Counts(int Plans, int Positions, int Sessions, int Tests, int Items, int Events, int DailyPlans,
        int Evaluations, int Ledger, int LedgerSum, int Skins, int Purchases, int Inventory, int Boxes, int ClassTests, int Timetable,
        int Feedback, int Remarks);

    private Counts CountsOf(int childId) => Read(db => new Counts(
        db.StudyPlans.Count(p => p.ChildId == childId),
        db.PlanPositions.Count(p => p.StudyPlan!.ChildId == childId),
        db.PracticeSessions.Count(s => s.StudyPlan!.ChildId == childId),
        db.TestAttempts.Count(t => t.StudyPlan!.ChildId == childId),
        db.ItemProgress.Count(i => i.ChildId == childId),
        db.ItemReviewEvents.Count(e => e.ChildId == childId),
        db.DailyPlans.Count(p => p.ChildId == childId),
        db.DailyEvaluations.Count(e => e.ChildId == childId),
        db.ChildPointsEntries.Count(e => e.ChildId == childId),
        db.ChildPointsEntries.Where(e => e.ChildId == childId).Sum(e => e.Amount),
        db.Children.Single(c => c.Id == childId).OwnedSkins.Count,
        db.ShopPurchases.Count(p => p.ChildId == childId),
        db.ChildInventories.Count(i => i.ChildId == childId),
        db.DailyBoxClaims.Count(b => b.ChildId == childId),
        db.Klassenarbeiten.Count(k => k.ChildId == childId),
        db.TimetableEntries.Count(t => t.ChildId == childId),
        db.ExerciseFeedbacks.Count(f => f.ChildId == childId),
        db.Remarks.Count(r => r.ChildId == childId)));

    /// <summary>
    /// AK 1, 3, 4, 6: after the cutoff the child's plans, positions, sessions, tests, learning state, history, daily plans and
    /// evaluations are gone, the counts in the answer say so, and everything earned or entered outside the plans is unchanged;
    /// feedback and the remark lose their position; the streak is 0. The sibling keeps everything. Red if the reset touches the
    /// ledger, skins, purchases, inventory, daily boxes, class tests or timetable (a list entry too many), leaves a learning state
    /// (a list entry too few), fails on a feedback reference, keeps the streak, or misses the child filter (sibling).
    /// </summary>
    [Fact]
    public async Task Stichtag_leert_Lernstand_und_Plaene_und_behaelt_das_Verdiente()
    {
        var father = await TestApi.AdultAsync(factory);
        var child = await SetupAsync(father);
        var sibling = await SetupAsync(father);
        var before = CountsOf(child.Id);
        var siblingBefore = CountsOf(sibling.Id);
        Assert.Equal(new Counts(1, 1, 1, 3, 1, 1, 2, 1, 1, 50, 2, 1, 1, 1, 1, 1, 1, 1), before);
        Assert.Equal(2, await StreakAsync(child.Id));

        var res = await father.PostAsJsonAsync(child.Cutoff, new { confirmation = child.Name });
        var body = await OkJsonAsync(res);

        Assert.Equal("Enforced", body.GetProperty("mode").GetString());
        Assert.Equal("2026-11-30", body.GetProperty("plannerSince").GetString());
        // B-1201, the reader: the child's trophy total still shows the 2 of the deleted run. Red (expected 2, measured 0) when
        // TrophiesAsync stops adding the carried sum.
        var student = await TestApi.ChildAsync(factory, child.Id, child.Pin);
        var tower = await OkJsonAsync(await student.GetAsync($"/api/v1/student/children/{child.Id}/tower-game"));
        Assert.Equal(2, tower.GetProperty("progress").GetProperty("trophies").GetInt32());
        Assert.Equal((1, 1, 1, 3, 1, 1, 2, 1), (body.GetProperty("studyPlans").GetInt32(), body.GetProperty("planPositions").GetInt32(),
            body.GetProperty("practiceSessions").GetInt32(), body.GetProperty("testAttempts").GetInt32(),
            body.GetProperty("itemProgress").GetInt32(), body.GetProperty("itemReviewEvents").GetInt32(),
            body.GetProperty("dailyPlans").GetInt32(), body.GetProperty("dailyEvaluations").GetInt32()));

        // Today's enforced plan is made at once and, with no study plan left, is empty - one daily plan, no evaluation row.
        Assert.Equal(before with
        {
            Plans = 0,
            Positions = 0,
            Sessions = 0,
            Tests = 0,
            Items = 0,
            Events = 0,
            DailyPlans = 1,
            Evaluations = 0,
        }, CountsOf(child.Id));
        Assert.Equal(siblingBefore with { DailyPlans = CountsOf(sibling.Id).DailyPlans }, CountsOf(sibling.Id));
        Assert.Equal(1, CountsOf(sibling.Id).Items);
        Assert.Equal(0, await StreakAsync(child.Id));
        Read(db =>
        {
            Assert.Null(db.ExerciseFeedbacks.Single(f => f.ChildId == child.Id).PlanPositionId);
            var remark = db.Remarks.Single(r => r.ChildId == child.Id);
            Assert.Null(remark.StudyPlanId);
            Assert.Null(remark.PlanPositionId);
            var stored = db.Children.Single(c => c.Id == child.Id);
            Assert.Equal(PlannerMode.Enforced, stored.PlannerMode);
            Assert.Equal(Today, stored.PlannerSince);
            Assert.Equal(PlannerMode.Shadow, db.Children.Single(c => c.Id == sibling.Id).PlannerMode);
            // The finished mixed review paid coins and stays; the open one lost its cards and goes. The sibling keeps both.
            Assert.Equal([4], db.MixedReviewRuns.Where(r => r.ChildId == child.Id).Select(r => r.CoinsAwarded).ToList());
            Assert.Equal(2, db.MixedReviewRuns.Count(r => r.ChildId == sibling.Id));
            // Tower runs go with their positions, their trophy sum stays on the child (B-1201). Red if the cutoff drops it (expected
            // 2 = the run's trophies, the sibling's own run is not carried).
            Assert.Equal((2, 0), (stored.TowerTrophiesCarried, db.Children.Single(c => c.Id == sibling.Id).TowerTrophiesCarried));
            Assert.Equal((0, 1), (db.TowerGameRuns.Count(r => r.ChildId == child.Id), db.TowerGameRuns.Count(r => r.ChildId == sibling.Id)));
            var plan = db.DailyPlans.Include(p => p.Tasks).Single(p => p.ChildId == child.Id);
            Assert.Equal((PlannerMode.Enforced, Today, 0), (plan.Mode, plan.Day, plan.Tasks.Count));
            return 0;
        });
    }

    /// <summary>
    /// AK 2: a failure in the middle of the reset (a trigger refuses the plan delete, after the switch and the first deletes) leaves
    /// the mode in shadow and every row in place. Red if the switch or a delete commits on its own (two saves instead of one
    /// transaction).
    /// </summary>
    [Fact]
    public async Task Abbruch_in_der_Mitte_laesst_Modus_und_Lernstand_stehen()
    {
        var father = await TestApi.AdultAsync(factory);
        var child = await SetupAsync(father);
        var before = CountsOf(child.Id);
        var trigger = $"stichtag_abbruch_{child.Id}";
        Sql($"CREATE TRIGGER {trigger} BEFORE DELETE ON StudyPlans WHEN OLD.ChildId = {child.Id} BEGIN SELECT RAISE(ABORT, 'injected'); END;");
        try
        {
            var res = await father.PostAsJsonAsync(child.Cutoff, new { confirmation = child.Name });
            Assert.Equal(HttpStatusCode.InternalServerError, res.StatusCode);
        }
        finally
        {
            Sql($"DROP TRIGGER {trigger};");
        }

        Assert.Equal(before, CountsOf(child.Id));
        Assert.Equal(PlannerMode.Shadow, Read(db => db.Children.Single(c => c.Id == child.Id).PlannerMode));
    }

    /// <summary>
    /// AK 5: a creator-only account gets 403, a foreign supervisor 404, the child 403; a missing or wrong confirmation and missing
    /// limits answer 400 validation_error and change nothing; a second cutoff answers 409 planner_already_live and leaves the plan the
    /// supervisor made after the first one; PATCH cannot leave the enforced mode (409), so no detour leads to a second reset, and resending
    /// Enforced is accepted. Red if a gate, the confirmation, the limits check, the second-call guard or the PATCH lock is missing.
    /// </summary>
    [Fact]
    public async Task Stichtag_prueft_Rolle_Eigentum_Bestaetigung_und_laeuft_einmal()
    {
        var father = await TestApi.AdultAsync(factory);
        var child = await SetupAsync(father);
        var bare = await SetupAsync(father, limits: false);
        var before = CountsOf(child.Id);
        var teacher = await TestApi.AdultAsync(factory, id: 2, pin: "9999");
        var stranger = await TestApi.AdultAsync(factory, id: 3, pin: "0001");
        var student = await TestApi.ChildAsync(factory, child.Id, child.Pin);
        var confirmed = new { confirmation = child.Name };

        Assert.Equal(HttpStatusCode.Forbidden, (await teacher.PostAsJsonAsync(child.Cutoff, confirmed)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.PostAsJsonAsync(child.Cutoff, confirmed)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await student.PostAsJsonAsync(child.Cutoff, confirmed)).StatusCode);
        await AssertCodeAsync(await father.PostAsJsonAsync(child.Cutoff, new { }), HttpStatusCode.BadRequest, "validation_error");
        await AssertCodeAsync(await father.PostAsJsonAsync(child.Cutoff, new { confirmation = "Jemand anderes" }),
            HttpStatusCode.BadRequest, "validation_error");
        await AssertCodeAsync(await father.PostAsJsonAsync(bare.Cutoff, new { confirmation = bare.Name }),
            HttpStatusCode.BadRequest, "validation_error");
        Assert.Equal(before, CountsOf(child.Id));
        Assert.Equal(PlannerMode.Off, Read(db => db.Children.Single(c => c.Id == bare.Id).PlannerMode));

        // Case and surrounding spaces of the name do not matter.
        await OkJsonAsync(await father.PostAsJsonAsync(child.Cutoff, new { confirmation = $"  {child.Name.ToUpperInvariant()} " }));
        var newPlan = TestApi.SeedLeitnerPosition(factory, await TestApi.CreateVocabExerciseAsync(father), (int)TestStage.FreeText,
            childId: child.Id).planId;
        await AssertCodeAsync(await father.PostAsJsonAsync(child.Cutoff, confirmed), HttpStatusCode.Conflict, "planner_already_live");
        // No detour to a second reset: the enforced mode cannot be left by PATCH, and resending it changes nothing.
        var url = $"/api/v1/supervisor/children/{child.Id}";
        foreach (var mode in new[] { "Shadow", "Off" })
            await AssertCodeAsync(await father.PatchAsJsonAsync(url, new { plannerMode = mode }), HttpStatusCode.Conflict, "planner_already_live");
        Assert.Equal("Enforced", (await OkJsonAsync(await father.PatchAsJsonAsync(url, new { plannerMode = "Enforced" })))
            .GetProperty("plannerMode").GetString());
        Assert.True(Read(db => db.StudyPlans.Any(p => p.Id == newPlan)));
    }

    /// <summary>
    /// Review finding: what the old plans still owe is booked before they go. The position's daily duty with a penalty of 5 was missed
    /// on Thursday and Friday and no login has settled it; a key result on the word's mastery is reached but unpaid. After the cutoff
    /// the ledger holds both. Red if the cutoff does not settle penalties or objective rewards before deleting.
    /// </summary>
    /// <summary>
    /// Merge review 2026-12-12 (B-221): a ladder rung reached but not yet booked - right after the migration that is the
    /// whole history - is booked before the reset empties the data its metric is computed from. A tower run that reached
    /// wave 12 goes with its position; the rungs 5 and 10 of <c>TowerBestWave</c> stay. Red when the cutoff no longer books
    /// the ladder first: no evaluation ran, the run is gone, and so are both rungs.
    /// </summary>
    [Fact]
    public async Task Stichtag_bucht_erreichte_Leiterstufen_vorher()
    {
        var father = await TestApi.AdultAsync(factory);
        var child = await SetupAsync(father);
        var now = factory.Clock.GetUtcNow().UtcDateTime;
        Write(db => db.TowerGameRuns.Add(new TowerGameRun
        {
            ChildId = child.Id,
            PlanPositionId = child.PositionId,
            Day = Today,
            StartedAt = now,
            LastBeatAt = now,
            EndedAt = now,
            Wave = 12,
        }));
        Assert.False(Read(db => db.LadderAwards.Any(l => l.ChildId == child.Id)));

        await OkJsonAsync(await father.PostAsJsonAsync(child.Cutoff, new { confirmation = child.Name }));

        Assert.False(Read(db => db.TowerGameRuns.Any(r => r.ChildId == child.Id)));
        Assert.Equal([5, 10], Read(db => db.LadderAwards
            .Where(l => l.ChildId == child.Id && l.Metric == ProgressMetric.TowerBestWave)
            .Select(l => l.Threshold).OrderBy(t => t).ToArray()));
    }

    /// <summary>
    /// B-1880: the learn level is counted from rows the cutoff deletes, so the cutoff carries the total over first. After it the
    /// child has the same XP and level as before, the carried part is the old total, and the counts cover the time since only.
    /// Red when the cutoff does not carry (XP fall to 0), carries without the level reading it, or carries a different total.
    /// </summary>
    [Fact]
    public async Task Stichtag_traegt_die_Lern_XP_ueber()
    {
        var father = await TestApi.AdultAsync(factory);
        var child = await SetupAsync(father);
        var url = $"/api/v1/supervisor/children/{child.Id}/level";
        var before = await (await father.GetAsync(url)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(2, before.GetProperty("testsPassed").GetInt32());
        Assert.Equal(0, before.GetProperty("carriedXp").GetInt32());
        var xp = before.GetProperty("xp").GetInt32();
        Assert.True(xp >= 50, $"two passed tests are worth at least 50 XP, got {xp}");

        await OkJsonAsync(await father.PostAsJsonAsync(child.Cutoff, new { confirmation = child.Name }));

        var after = await (await father.GetAsync(url)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal((xp, before.GetProperty("level").GetInt32(), xp), (after.GetProperty("xp").GetInt32(),
            after.GetProperty("level").GetInt32(), after.GetProperty("carriedXp").GetInt32()));
        Assert.Equal((0, 0, 0), (after.GetProperty("correctAnswers").GetInt32(), after.GetProperty("goalsMet").GetInt32(),
            after.GetProperty("testsPassed").GetInt32()));

        // A second cutoff (switched back to off in between) carries the same total over: it replaces the floor, it does not add to it.
        Write(db => db.Children.Single(c => c.Id == child.Id).PlannerMode = PlannerMode.Off);
        await OkJsonAsync(await father.PostAsJsonAsync(child.Cutoff, new { confirmation = child.Name }));
        var again = await (await father.GetAsync(url)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal((xp, xp), (again.GetProperty("xp").GetInt32(), again.GetProperty("carriedXp").GetInt32()));
    }

    [Fact]
    public async Task Stichtag_bucht_offene_Malus_und_Zielbelohnungen_vorher()
    {
        var father = await TestApi.AdultAsync(factory);
        var child = await SetupAsync(father);
        Write(db =>
        {
            db.PlanPositions.Single(p => p.Id == child.PositionId).PenaltyCoins = 5;
            foreach (var item in db.ItemProgress.Where(i => i.ChildId == child.Id))
            {
                item.MasteryPercent = 90;
                item.IntroducedAt = Thursday;
            }
            var exerciseId = db.PlanPositions.Single(p => p.Id == child.PositionId).ExerciseId;
            // The objective reads the subject through the exercise's series, as the evaluation does.
            var seriesSubject = db.Exercises.Where(e => e.Id == exerciseId).Select(e => e.SeriesUnit!.Series!.SubjectId).Single();
            Assert.NotNull(seriesSubject);
            db.Objectives.Add(new Objective
            {
                ChildId = child.Id,
                Title = "Wörter sitzen",
                Kind = ObjectiveKind.Committed,
                RewardPerKeyResult = 7,
                KeyResults = [new KeyResult { SubjectId = seriesSubject.Value, ExerciseId = exerciseId, Metric = KeyResultMetric.AvgMastery, TargetValue = 50 }],
            });
        });

        await OkJsonAsync(await father.PostAsJsonAsync(child.Cutoff, new { confirmation = child.Name }));

        var booked = Read(db => db.ChildPointsEntries.Where(e => e.ChildId == child.Id)
            .Select(e => new { e.Kind, e.Amount }).ToList());
        Assert.Equal(-10, booked.Where(e => e.Kind == PointKind.GoalPenalty).Sum(e => e.Amount));
        Assert.Equal(7, booked.Where(e => e.Kind == PointKind.ObjectiveCoins).Sum(e => e.Amount));
    }

    /// <summary>
    /// The way out the PATCH names: before the cutoff, PATCH plannerMode=Enforced is refused with a message that names
    /// planner/cutoff, and taking it switches the mode. Red if the PATCH switches on its own (no reset) or names no way out.
    /// </summary>
    [Fact]
    public async Task Patch_auf_scharf_verweist_auf_den_Stichtag_und_der_Weg_fuehrt_hin()
    {
        var father = await TestApi.AdultAsync(factory);
        var child = await SetupAsync(father);
        var url = $"/api/v1/supervisor/children/{child.Id}";

        var refused = await father.PatchAsJsonAsync(url, new { plannerMode = "Enforced" });
        var problem = await AssertCodeAsync(refused, HttpStatusCode.BadRequest, "validation_error");
        Assert.Contains("planner/cutoff", problem.GetProperty("detail").GetString());
        Assert.Equal(PlannerMode.Shadow, Read(db => db.Children.Single(c => c.Id == child.Id).PlannerMode));

        await OkJsonAsync(await father.PostAsJsonAsync(child.Cutoff, new { confirmation = child.Name }));
        var after = await OkJsonAsync(await father.GetAsync(url));
        Assert.Equal("Enforced", after.GetProperty("plannerMode").GetString());
    }

    /// <summary>
    /// AK 7: after the cutoff the supervisor makes a new plan; on the next learning day the planner makes an enforced plan from it,
    /// without a profile at the floor of new words. Red if the enforced planner makes no plan without a profile, or the reset leaves
    /// day evaluations behind that give it a tempo.
    /// </summary>
    [Fact]
    public async Task Nach_dem_Stichtag_plant_der_Planer_scharf_am_Boden()
    {
        var father = await TestApi.AdultAsync(factory);
        var child = await SetupAsync(father);
        Write(db => db.DailyEvaluations.Add(new DailyEvaluation { ChildId = child.Id, Day = Thursday, NewWords = 6, ConsolidatedWords = 6 }));
        await OkJsonAsync(await father.PostAsJsonAsync(child.Cutoff, new { confirmation = child.Name }));

        var words = new[] { ("a", "eins"), ("b", "zwei"), ("c", "drei"), ("d", "vier"), ("e", "fünf") };
        TestApi.SeedLeitnerPosition(factory, await TestApi.CreateVocabExerciseAsync(father, words), (int)TestStage.FreeText,
            childId: child.Id, introduced: false);
        factory.Clock.FreezeAt(new DateTimeOffset(2026, 12, 1, 7, 0, 0, TimeSpan.Zero));

        var plans = await OkJsonAsync(await father.GetAsync($"/api/v1/supervisor/children/{child.Id}/daily-plans"));
        var tomorrow = plans.EnumerateArray().First();
        Assert.Equal("2026-12-01", tomorrow.GetProperty("day").GetString());
        Assert.Equal("Enforced", tomorrow.GetProperty("mode").GetString());
        Assert.Equal(1, tomorrow.GetProperty("tasks").GetArrayLength());
        Assert.Equal(2, tomorrow.GetProperty("newWordsBudget").GetInt32());
    }

    private static async Task<JsonElement> OkJsonAsync(HttpResponseMessage res)
    {
        Assert.True(res.IsSuccessStatusCode, $"{(int)res.StatusCode}: {await res.Content.ReadAsStringAsync()}");
        return await res.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static async Task<JsonElement> AssertCodeAsync(HttpResponseMessage res, HttpStatusCode status, string code)
    {
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(res.StatusCode == status, $"{(int)res.StatusCode}: {body}");
        Assert.Equal(code, body.GetProperty("code").GetString());
        return body;
    }

    private async Task<int> StreakAsync(int childId)
    {
        using var scope = factory.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<PositionProgressService>()
            .ChildStreakAsync(childId, Today, int.MaxValue, CancellationToken.None);
    }

    private void Sql(string sql)
    {
        using var scope = factory.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<PuglingDbContext>().Database.ExecuteSqlRaw(sql);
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
