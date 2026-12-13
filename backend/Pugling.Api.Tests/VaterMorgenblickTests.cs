using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// B-748 and B-592: the father's morning look per child on <c>GET supervisor/children/at-a-glance</c> - did the child work on
/// the last day that counted, where does it stand (grade level), what can be expected of the next class test, and how many coins
/// its open duties still cost tonight. Sunday is free (<see cref="LerntageWebAppFactory"/>); today is Monday 2026-11-30, noon,
/// unless a case moves the clock. Past days are seeded in the database. Each case names the change that turns it red.
/// </summary>
public class VaterMorgenblickTests : IClassFixture<LerntageWebAppFactory>
{
    private const string Url = "/api/v1/supervisor/children/at-a-glance";
    private static readonly DateOnly Monday = new(2026, 11, 30);
    private static readonly DateOnly Sunday = Monday.AddDays(-1);
    private static readonly DateOnly Saturday = Monday.AddDays(-2);
    private static readonly DateOnly Thursday = Monday.AddDays(-4);
    private static readonly DateOnly NextFriday = Monday.AddDays(4);
    private static readonly DateOnly NextSaturday = Monday.AddDays(5);

    private readonly LerntageWebAppFactory factory;

    public VaterMorgenblickTests(LerntageWebAppFactory factory)
    {
        this.factory = factory;
        At(Monday);
    }

    private void At(DateOnly day) => factory.Clock.FreezeAt(new DateTimeOffset(day.ToDateTime(new TimeOnly(12, 0)), TimeSpan.Zero));

    // A fresh supervisor, so each glance lists only this case's children.
    private async Task<HttpClient> FreshAdultAsync()
    {
        var pin = "7" + Random.Shared.Next(100, 999);
        var res = await factory.CreateClient().PostAsJsonAsync("/api/v1/supervisor/adults", new { name = TestApi.UniqueName("Morgen"), pin });
        res.EnsureSuccessStatusCode();
        var id = (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        return await TestApi.AdultAsync(factory, id, pin);
    }

    private static async Task<int> ChildAsync(HttpClient father, string name) =>
        await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName(name), pin = "5" + Random.Shared.Next(100, 999) }));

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

    // One position of the given cadence and penalty in a plan of the child that started three weeks ago; more positions join
    // the same plan.
    private async Task<(int PlanId, int PositionId)> DutyAsync(HttpClient father, int childId, GoalCadence cadence, int penalty)
    {
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father);
        var (planId, positionId) = TestApi.SeedLeitnerPosition(factory, exerciseId, (int)TestStage.FreeText, childId: childId,
            cadence: cadence);
        var start = Monday.AddDays(-21);
        Write(db =>
        {
            var plan = db.StudyPlans.Single(p => p.Id == planId);
            plan.StartDate = start;
            plan.EndDate = Monday.AddDays(60);
            var pos = db.PlanPositions.Single(p => p.Id == positionId);
            pos.CreatedAt = start.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            pos.PenaltyCoins = penalty;
        });
        return (planId, positionId);
    }

    private int AddPosition(int planId, GoalCadence cadence, int penalty)
    {
        var id = 0;
        Write(db =>
        {
            var first = db.PlanPositions.Where(p => p.StudyPlanId == planId).OrderBy(p => p.Id).First();
            var pos = new PlanPosition
            {
                StudyPlanId = planId,
                ExerciseId = first.ExerciseId,
                Order = db.PlanPositions.Count(p => p.StudyPlanId == planId),
                Stage = first.Stage,
                Cadence = cadence,
                UseLeitner = true,
                PointsGoalMet = 10,
                PenaltyCoins = penalty,
                CreatedAt = first.CreatedAt,
            };
            db.PlanPositions.Add(pos);
            db.SaveChanges();
            id = pos.Id;
        });
        return id;
    }

    // A graded test of the position on `day`: passed meets its goal, failed only starts the penalty clock (B-535).
    private void Tested(int planId, int positionId, DateOnly day, bool passed = true)
    {
        var at = day.ToDateTime(new TimeOnly(10, 0), DateTimeKind.Utc);
        Write(db => db.TestAttempts.Add(new TestAttempt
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
        }));
    }

    private static async Task<JsonElement> RowAsync(HttpClient father, int childId)
    {
        var glance = await father.GetFromJsonAsync<JsonElement>(Url);
        return glance.GetProperty("children").EnumerateArray().Single(c => c.GetProperty("childId").GetInt32() == childId);
    }

    private static string Outcome(JsonElement row) => row.GetProperty("lastDutyDay").GetProperty("outcome").GetString()!;

    // ---- B-748: the last duty day ----

    /// <summary>
    /// B-748 AK 1/2: on a Monday the last duty day is Saturday (Sunday is free), with its date - met for the child that passed
    /// on Saturday, missed for the one that did nothing, a pause for the one without a plan. Red when the free Sunday is
    /// taken as the last day (it would read as a pause for both), when the window's last day is today, or when a day without
    /// duty maps to "missed".
    /// </summary>
    [Fact]
    public async Task Montag_Zeigt_Den_Samstag_Mit_Seinem_Ausgang()
    {
        var father = await FreshAdultAsync();
        var fleissig = await ChildAsync(father, "Fleissig");
        var faul = await ChildAsync(father, "Faul");
        var ohnePlan = await ChildAsync(father, "OhnePlan");
        var (planF, posF) = await DutyAsync(father, fleissig, GoalCadence.Daily, 5);
        await DutyAsync(father, faul, GoalCadence.Daily, 5);
        Tested(planF, posF, Saturday);

        foreach (var childId in new[] { fleissig, faul, ohnePlan })
            Assert.Equal("2026-11-28", (await RowAsync(father, childId)).GetProperty("lastDutyDay").GetProperty("date").GetString());
        Assert.Equal("Done", Outcome(await RowAsync(father, fleissig)));
        Assert.Equal("Missed", Outcome(await RowAsync(father, faul)));
        Assert.Equal("Pause", Outcome(await RowAsync(father, ohnePlan)));
    }

    /// <summary>
    /// B-748 AK 2: a pause over Saturday reads as a pause, never as missed, although the plan's goal stayed open. Red when the
    /// line reads the plan's goals instead of the duty calendar.
    /// </summary>
    [Fact]
    public async Task Pause_Am_Letzten_Pflichttag_Ist_Neutral()
    {
        var father = await FreshAdultAsync();
        var childId = await ChildAsync(father, "Krank");
        await DutyAsync(father, childId, GoalCadence.Daily, 5);
        var res = await father.PostAsJsonAsync($"/api/v1/supervisor/children/{childId}/pauses",
            new { from = Saturday, until = Saturday, note = "krank" });
        Assert.True(res.IsSuccessStatusCode, await res.Content.ReadAsStringAsync());

        Assert.Equal("Pause", Outcome(await RowAsync(father, childId)));
    }

    /// <summary>
    /// B-748 AK 3: the line and the father's timeline read the same day the same way - for a met and a missed Saturday the
    /// day view of <c>children/overview</c> says the same. Red when the line computes its own duty rule (for instance the
    /// tasks of the daily evaluation) and the two drift.
    /// </summary>
    [Fact]
    public async Task Zeile_Und_Zeitachse_Widersprechen_Sich_Nicht()
    {
        var father = await FreshAdultAsync();
        var fleissig = await ChildAsync(father, "Ampel-Ja");
        var faul = await ChildAsync(father, "Ampel-Nein");
        var (planF, posF) = await DutyAsync(father, fleissig, GoalCadence.Daily, 5);
        await DutyAsync(father, faul, GoalCadence.Daily, 5);
        Tested(planF, posF, Saturday);

        var overview = await father.GetFromJsonAsync<JsonElement>(
            $"/api/v1/supervisor/children/overview?from={Saturday:yyyy-MM-dd}&to={Saturday:yyyy-MM-dd}&granularity=Day");
        foreach (var childId in new[] { fleissig, faul })
        {
            var day = overview.GetProperty("children").EnumerateArray().Single(c => c.GetProperty("childId").GetInt32() == childId)
                .GetProperty("periods").EnumerateArray().Single();
            Assert.Equal(day.GetProperty("dutyDone").GetBoolean() ? "Done" : "Missed", Outcome(await RowAsync(father, childId)));
        }
    }

    // ---- B-592: what is still due tonight ----

    /// <summary>
    /// B-592 AK 1: on Monday three daily duties - one open at 5 coins, one met at 7, one open without a penalty - and an open
    /// weekly goal at 4. Due tonight: 5; the week is not named before Friday. Red when a met goal counts (12), when the
    /// penalty of a weekly goal enters the day (9), or when the week is named on a Monday.
    /// </summary>
    [Fact]
    public async Task Heute_Droht_Nur_Die_Offene_Tagespflicht_Mit_Malus()
    {
        var father = await FreshAdultAsync();
        var childId = await ChildAsync(father, "Droht");
        var (planId, open) = await DutyAsync(father, childId, GoalCadence.Daily, 5);
        var met = AddPosition(planId, GoalCadence.Daily, 7);
        AddPosition(planId, GoalCadence.Daily, 0);
        AddPosition(planId, GoalCadence.Weekly, 4);
        Tested(planId, met, Monday);

        var duty = (await RowAsync(father, childId)).GetProperty("duty");

        Assert.Equal(5, duty.GetProperty("penaltyCoinsToday").GetInt32());
        Assert.Equal(JsonValueKind.Null, duty.GetProperty("penaltyCoinsThisWeek").ValueKind);
    }

    /// <summary>
    /// B-592 AK 1, decision 4: from Friday the open weekly goal's price is named (4), next to the day's (5). Red when the week
    /// is never named or the Friday rule is missing.
    /// </summary>
    [Fact]
    public async Task Ab_Freitag_Droht_Auch_Die_Woche()
    {
        var father = await FreshAdultAsync();
        var childId = await ChildAsync(father, "Woche");
        var (planId, _) = await DutyAsync(father, childId, GoalCadence.Daily, 5);
        AddPosition(planId, GoalCadence.Weekly, 4);
        At(NextFriday);

        var duty = (await RowAsync(father, childId)).GetProperty("duty");

        Assert.Equal(5, duty.GetProperty("penaltyCoinsToday").GetInt32());
        Assert.Equal(4, duty.GetProperty("penaltyCoinsThisWeek").GetInt32());
    }

    /// <summary>
    /// B-592 AK 1: on the free Sunday and on a paused Friday nothing is due - neither the day nor the week. Red when the gate
    /// on the duty day is dropped (the open weekly goal would show on Sunday, the daily goal in the pause).
    /// </summary>
    [Fact]
    public async Task Sonntag_Und_Pause_Drohen_Nichts()
    {
        var father = await FreshAdultAsync();
        var childId = await ChildAsync(father, "Frei");
        var (planId, _) = await DutyAsync(father, childId, GoalCadence.Daily, 5);
        AddPosition(planId, GoalCadence.Weekly, 4);

        At(Sunday);
        var sunday = (await RowAsync(father, childId)).GetProperty("duty");
        Assert.Equal(0, sunday.GetProperty("penaltyCoinsToday").GetInt32());
        Assert.Equal(JsonValueKind.Null, sunday.GetProperty("penaltyCoinsThisWeek").ValueKind);

        At(Monday);
        var res = await father.PostAsJsonAsync($"/api/v1/supervisor/children/{childId}/pauses",
            new { from = NextFriday, until = NextFriday, note = "krank" });
        Assert.True(res.IsSuccessStatusCode, await res.Content.ReadAsStringAsync());
        At(NextFriday);
        var paused = (await RowAsync(father, childId)).GetProperty("duty");
        Assert.Equal(0, paused.GetProperty("penaltyCoinsToday").GetInt32());
        Assert.Equal(JsonValueKind.Null, paused.GetProperty("penaltyCoinsThisWeek").ValueKind);
    }

    private async Task<int> SettleAsync(int childId, DateOnly today)
    {
        using var scope = factory.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<PositionProgressService>()
            .SettleClosedPeriodsAsync(childId, today, CancellationToken.None);
    }

    private int PenaltyBooked(int childId) =>
        -Read(db => db.ChildPointsEntries.Where(e => e.ChildId == childId && e.Kind == PointKind.GoalPenalty).Sum(e => e.Amount));

    /// <summary>
    /// B-592 AK 3 and AK 5: Friday noon the father reads 5 coins due for a child's open daily goal (played on Thursday, so
    /// its penalty clock runs) - and Saturday's settlement books exactly 5. Its twin, whose glance nobody opened, pays the
    /// same: reading the line grants no grace. Red when the line names a price the settlement does not book, or when
    /// reading the glance changes the booking.
    /// </summary>
    [Fact]
    public async Task Anzeige_Gleicht_Der_Buchung_Mit_Und_Ohne_Abruf()
    {
        var father = await FreshAdultAsync();
        var gesehen = await ChildAsync(father, "Gesehen");
        var ungesehen = await ChildAsync(father, "Ungesehen");
        foreach (var childId in new[] { gesehen, ungesehen })
        {
            var (planId, positionId) = await DutyAsync(father, childId, GoalCadence.Daily, 5);
            Write(db =>
            {
                // Begins on Thursday, so Friday is the only closed duty day on Saturday.
                var plan = db.StudyPlans.Single(p => p.Id == planId);
                plan.StartDate = NextFriday.AddDays(-1);
                db.PlanPositions.Single(p => p.Id == positionId).CreatedAt = plan.StartDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            });
            Tested(planId, positionId, NextFriday.AddDays(-1));
        }
        At(NextFriday);
        var shown = (await RowAsync(father, gesehen)).GetProperty("duty").GetProperty("penaltyCoinsToday").GetInt32();

        At(NextSaturday);
        await SettleAsync(gesehen, NextSaturday);
        await SettleAsync(ungesehen, NextSaturday);

        Assert.Equal(5, shown);
        Assert.Equal(shown, PenaltyBooked(gesehen));
        Assert.Equal(PenaltyBooked(gesehen), PenaltyBooked(ungesehen));
    }

    /// <summary>
    /// B-592 decision 3, the known gap to AK 3: a plan the child never played shows its price to the child (B-1024: the threat
    /// is meant to open it) and so to the father, but the settlement starts only with the first play (B-535) and books nothing.
    /// Pinned on purpose, so a change to either side is a decision, not a drift. Red when the father's line gets its own
    /// first-play gate, or the settlement starts charging unplayed plans.
    /// </summary>
    [Fact]
    public async Task Ungespielter_Plan_Droht_Wie_Beim_Kind_Ohne_Buchung()
    {
        var father = await FreshAdultAsync();
        var childId = await ChildAsync(father, "Ungespielt");
        var (planId, positionId) = await DutyAsync(father, childId, GoalCadence.Daily, 5);
        Write(db =>
        {
            var plan = db.StudyPlans.Single(p => p.Id == planId);
            plan.StartDate = NextFriday.AddDays(-1);
            db.PlanPositions.Single(p => p.Id == positionId).CreatedAt = plan.StartDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            db.PositionItemProgress.RemoveRange(db.PositionItemProgress.Where(p => p.PlanPositionId == positionId));
        });
        At(NextFriday);
        var shown = (await RowAsync(father, childId)).GetProperty("duty").GetProperty("penaltyCoinsToday").GetInt32();

        At(NextSaturday);
        await SettleAsync(childId, NextSaturday);

        Assert.Equal(5, shown);
        Assert.Equal(0, PenaltyBooked(childId));
    }

    /// <summary>
    /// B-592 AK 3, enforced planner: Friday's plan holds one task at the child's 3 coins per missed task; the position's own
    /// penalty (5) is not charged on such a day. The line names 3, and Saturday's settlement books 3. Red when the line reads
    /// the position's penalty instead of the task's amount.
    /// </summary>
    [Fact]
    public async Task Scharfe_Tagesaufgabe_Zeigt_Den_Gebuchten_Betrag()
    {
        var father = await FreshAdultAsync();
        var childId = await ChildAsync(father, "Planer");
        var (planId, positionId) = await DutyAsync(father, childId, GoalCadence.Daily, 5);
        Write(db =>
        {
            // Begins on Friday, so the planner's day is the only closed duty day on Saturday.
            var plan = db.StudyPlans.Single(p => p.Id == planId);
            plan.StartDate = NextFriday;
            db.PlanPositions.Single(p => p.Id == positionId).CreatedAt = NextFriday.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            var child = db.Children.Single(c => c.Id == childId);
            child.PlannerMode = PlannerMode.Enforced;
            child.PlannerSince = NextFriday;
            child.PenaltyCoinsPerMissedTask = 3;
            db.DailyPlans.Add(new DailyPlan
            {
                ChildId = childId,
                Day = NextFriday,
                Mode = PlannerMode.Enforced,
                NewWordsBudget = 2,
                CreatedAt = NextFriday.ToDateTime(new TimeOnly(6, 0), DateTimeKind.Utc),
                Tasks = [new DailyTask { PlanPositionId = positionId, ExerciseId = TestApi.ExerciseOf(db, positionId), ExerciseTitle = "Aufgabe", Order = 1, Reason = "Test" }],
            });
        });
        At(NextFriday);
        var shown = (await RowAsync(father, childId)).GetProperty("duty").GetProperty("penaltyCoinsToday").GetInt32();

        At(NextSaturday);
        await SettleAsync(childId, NextSaturday);

        Assert.Equal(3, shown);
        Assert.Equal(shown, PenaltyBooked(childId));
    }

    // ---- B-748: grade level and expected grade ----

    // A vocabulary exercise of `count` words in a subject of its own.
    private async Task<(int SubjectId, int ExerciseId)> VocabSubjectAsync(HttpClient father, string prefix, int count)
    {
        var subjectId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/creator/subjects", new { name = TestApi.UniqueName(prefix) }));
        var (seriesId, unitId) = await TestApi.CreateSeriesAndUnitAsync(father, subjectId, "Unit 1");
        var tag = Guid.NewGuid().ToString("N")[..8];
        var exerciseId = await TestApi.IdAsync(await father.PostAsJsonAsync(
            $"/api/v1/creator/textbook-series/{seriesId}/units/{unitId}/vocabulary", new
            {
                title = prefix,
                orderIndex = 1,
                rewardPoints = 10,
                config = new
                {
                    direction = "front-to-back",
                    sourceLang = "en",
                    targetLang = "de",
                    items = Enumerable.Range(0, count).Select(i => new { front = $"{prefix}{tag}w{i}", back = $"{prefix}{tag}b{i}" }),
                },
            }));
        return (subjectId, exerciseId);
    }

    // An active plan of the child in `subjectId` with one daily duty per exercise id given.
    private void SubjectPlan(int childId, int subjectId, params int[] exerciseIds) => Write(db =>
    {
        var plan = new StudyPlan
        {
            ChildId = childId,
            Title = "Fach-Plan",
            SubjectId = subjectId,
            StartDate = Monday.AddDays(-7),
            EndDate = Monday.AddDays(30),
            Active = true,
        };
        var order = 0;
        foreach (var id in exerciseIds)
            plan.Positions.Add(new PlanPosition { ExerciseId = id, Order = order++, Stage = (int)TestStage.FreeText, Cadence = GoalCadence.Daily, UseLeitner = true });
        db.StudyPlans.Add(plan);
    });

    // Every word of the exercise mastered (box 5) for the child.
    private void Mastered(int childId, int exerciseId) => Write(db =>
    {
        foreach (var item in db.ExerciseItems.Where(i => i.ExerciseId == exerciseId).ToList())
            db.ItemProgress.Add(new ItemProgress
            {
                ChildId = childId,
                ItemId = item.Id,
                ExerciseId = exerciseId,
                VocabularyId = item.VocabularyId,
                Box = 5,
                MasteryPercent = 100,
            });
    });

    private void ClassTest(int childId, int? subjectId, int inDays) => Write(db => db.Klassenarbeiten.Add(new Klassenarbeit
    {
        ChildId = childId,
        SubjectId = subjectId,
        Title = "Arbeit",
        ScheduledDate = Monday.AddDays(inDays),
        Status = KlassenarbeitStatus.Planned,
    }));

    private static async Task<int> HubLevelAsync(HttpClient father, int childId, int subjectId) =>
        (await father.GetFromJsonAsync<JsonElement>($"/api/v1/supervisor/children/{childId}/subject-levels"))
            .EnumerateArray().Single(l => l.GetProperty("subjectId").GetInt32() == subjectId).GetProperty("level").GetInt32();

    /// <summary>
    /// B-748 AK 1, decisions 3 and 6: the next class test is in the weak subject (nothing mastered, level 6); the card's level
    /// is that subject's, the expected grade is the same 6 with the light "at risk" and its source - although the strong
    /// subject (all mastered) carries more duties. The hub reads the same number. Red when the level ignores the test's
    /// subject, the light is off by a band, or the source is missing.
    /// </summary>
    [Fact]
    public async Task Naechste_Arbeit_Bestimmt_Fach_Stufe_Und_Erwartete_Note()
    {
        var father = await FreshAdultAsync();
        var childId = await ChildAsync(father, "Stufe");
        var (stark, starkA) = await VocabSubjectAsync(father, "Stark", 5);
        var (_, starkB) = await VocabSubjectAsync(father, "StarkB", 5);
        var (schwach, schwachA) = await VocabSubjectAsync(father, "Schwach", 5);
        SubjectPlan(childId, stark, starkA, starkB);
        SubjectPlan(childId, schwach, schwachA);
        Mastered(childId, starkA);
        Mastered(childId, starkB);
        ClassTest(childId, schwach, 5);

        var row = await RowAsync(father, childId);

        Assert.Equal(schwach, row.GetProperty("level").GetProperty("subjectId").GetInt32());
        Assert.Equal(6, row.GetProperty("level").GetProperty("level").GetInt32());
        var next = row.GetProperty("nextClassTest");
        Assert.Equal(6, next.GetProperty("expectedGrade").GetInt32());
        Assert.Equal("AtRisk", next.GetProperty("outlook").GetString());
        Assert.Equal("SubjectLevel", next.GetProperty("expectedGradeSource").GetString());
        Assert.Equal(6, await HubLevelAsync(father, childId, schwach));
    }

    /// <summary>
    /// B-748 decision 6: without a class test the card shows the level of the subject with the most duties - the strong one
    /// (two duties, all mastered, level 1) over the weak one (one duty and two free positions). Red when the choice ignores the
    /// duty count (the weak subject sorts first by name), counts free positions as duties, or reads no level at all.
    /// </summary>
    [Fact]
    public async Task Ohne_Arbeit_Zaehlt_Das_Fach_Mit_Der_Meisten_Pflicht()
    {
        var father = await FreshAdultAsync();
        var childId = await ChildAsync(father, "Pflichtfach");
        var (stark, starkA) = await VocabSubjectAsync(father, "Zstark", 5);
        var (_, starkB) = await VocabSubjectAsync(father, "ZstarkB", 5);
        var (schwach, schwachA) = await VocabSubjectAsync(father, "Aschwach", 5);
        SubjectPlan(childId, stark, starkA, starkB);
        SubjectPlan(childId, schwach, schwachA);
        Write(db =>
        {
            var plan = db.StudyPlans.Single(p => p.ChildId == childId && p.SubjectId == schwach);
            foreach (var order in new[] { 1, 2 })
                db.PlanPositions.Add(new PlanPosition
                {
                    StudyPlanId = plan.Id,
                    ExerciseId = schwachA,
                    Order = order,
                    Stage = (int)TestStage.FreeText,
                    Cadence = GoalCadence.None,
                    UseLeitner = true,
                });
        });
        Mastered(childId, starkA);
        Mastered(childId, starkB);

        var level = (await RowAsync(father, childId)).GetProperty("level");

        Assert.Equal(stark, level.GetProperty("subjectId").GetInt32());
        Assert.Equal(await HubLevelAsync(father, childId, stark), level.GetProperty("level").GetInt32());
        Assert.Equal(1, level.GetProperty("level").GetInt32());
    }

    /// <summary>
    /// B-748 AK 5: a class test without a subject gives no expected grade - no light, no source - while the card's level falls
    /// back to the subject of the child's duties; a child without any measured level shows none. Red when a stand-in value
    /// appears, or the test without subject leaves the card without its level.
    /// </summary>
    [Fact]
    public async Task Ohne_Fach_Oder_Stufe_Keine_Einschaetzung()
    {
        var father = await FreshAdultAsync();
        var childId = await ChildAsync(father, "OhneFach");
        var ohneStufe = await ChildAsync(father, "OhneStufe");
        await DutyAsync(father, childId, GoalCadence.Daily, 5);
        ClassTest(childId, null, 3);
        ClassTest(ohneStufe, null, 3);

        var row = await RowAsync(father, childId);

        Assert.Equal(JsonValueKind.Object, row.GetProperty("level").ValueKind);
        Assert.Equal(JsonValueKind.Null, (await RowAsync(father, ohneStufe)).GetProperty("level").ValueKind);
        var next = row.GetProperty("nextClassTest");
        Assert.Equal(JsonValueKind.Null, next.GetProperty("expectedGrade").ValueKind);
        Assert.Equal(JsonValueKind.Null, next.GetProperty("outlook").ValueKind);
        Assert.Equal(JsonValueKind.Null, next.GetProperty("expectedGradeSource").ValueKind);
    }

    /// <summary>B-748 decision 3: the bands of the light. Red when a grade falls into the neighbouring band.</summary>
    [Theory]
    [InlineData(1, "Good")]
    [InlineData(3, "Good")]
    [InlineData(4, "Shaky")]
    [InlineData(5, "AtRisk")]
    [InlineData(6, "AtRisk")]
    public void Ampel_Je_Note(int grade, string outlook) =>
        Assert.Equal(outlook, ChildrenGlanceService.OutlookOf(grade).ToString());
}
