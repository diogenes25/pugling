using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1206: the child reads at each task why it is due today, and its own curve of consolidated words. The reason stands only at a
/// task in force for the child (today's enforced plan, not struck); the curve sums the child's own evaluation rows per evaluated
/// day and carries neither error kinds nor another child's figures. Today is Monday 2026-11-30, noon. Each case names the change
/// that turns it red.
/// </summary>
public class SohnBegruendungKurveTests : IClassFixture<LerntageWebAppFactory>
{
    private static readonly DateOnly Today = new(2026, 11, 30);
    private const string ChildPin = "5814";

    private readonly LerntageWebAppFactory factory;

    public SohnBegruendungKurveTests(LerntageWebAppFactory factory)
    {
        this.factory = factory;
        factory.Clock.FreezeAt(new DateTimeOffset(2026, 11, 30, 12, 0, 0, TimeSpan.Zero));
    }

    private sealed record Setup(HttpClient Father, HttpClient Child, int ChildId, int PositionId);

    private async Task<Setup> SetupAsync()
    {
        var father = await TestApi.AdultAsync(factory);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Begruendung-Kind"), pin = ChildPin }));
        var (planId, positionId) = TestApi.SeedLeitnerPosition(factory,
            await TestApi.CreateVocabExerciseAsync(father, [("one", "eins"), ("two", "zwei")]), (int)TestStage.FreeText,
            childId: childId);
        Write(db =>
        {
            var plan = db.StudyPlans.Single(p => p.Id == planId);
            plan.StartDate = Today.AddDays(-7);
            plan.EndDate = Today.AddDays(30);
        });
        return new Setup(father, await TestApi.ChildAsync(factory, childId, ChildPin), childId, positionId);
    }

    private void DayPlan(Setup s, PlannerMode mode, DateOnly day, bool struck = false, string reason = "2 fällige Wiederholungen") =>
        Write(db =>
        db.DailyPlans.Add(new DailyPlan
        {
            ChildId = s.ChildId,
            Day = day,
            Mode = mode,
            NewWordsBudget = 2,
            CreatedAt = day.ToDateTime(new TimeOnly(6, 0), DateTimeKind.Utc),
            Tasks =
            [
                new DailyTask
                {
                    PlanPositionId = s.PositionId, ExerciseId = TestApi.ExerciseOf(db, s.PositionId), ExerciseTitle = "Aufgabe",
                    Order = 1, NewWords = 2, Reason = reason, StruckAt = struck ? DateTime.UtcNow : null,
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

    private static async Task<string?> ReasonAsync(Setup s)
    {
        var today = await s.Child.GetFromJsonAsync<JsonElement>($"/api/v1/student/children/{s.ChildId}/today");
        var pos = today.GetProperty("positions").EnumerateArray().Single(p => p.GetProperty("positionId").GetInt32() == s.PositionId);
        var reason = pos.GetProperty("taskReason");
        return reason.ValueKind == JsonValueKind.Null ? null : reason.GetString();
    }

    /// <summary>
    /// AK 1, the reason: a task of today's enforced plan carries its reason into the child's day. Red when the today view drops the
    /// reason (the field stays null).
    /// </summary>
    [Fact]
    public async Task Aufgabe_Im_Scharfen_Plan_Traegt_Ihre_Begruendung()
    {
        var s = await SetupAsync();
        DayPlan(s, PlannerMode.Enforced, Today);

        Assert.Equal("2 fällige Wiederholungen", await ReasonAsync(s));
    }

    /// <summary>
    /// The reason stands only at a task in force: not in a shadow plan (it does not bind the child, B-734), not at a struck task
    /// (it owes nothing, B-1203) and not from yesterday's plan. Red when the reader drops the mode, the strike or the day from its
    /// query - each row turns red under exactly one of them.
    /// </summary>
    [Theory]
    [InlineData("Shadow", false, 0)]
    [InlineData("Enforced", true, 0)]
    [InlineData("Enforced", false, -1)]
    public async Task Ohne_Geltende_Aufgabe_Keine_Begruendung(string mode, bool struck, int dayOffset)
    {
        var s = await SetupAsync();
        DayPlan(s, Enum.Parse<PlannerMode>(mode), Today.AddDays(dayOffset), struck);

        Assert.Null(await ReasonAsync(s));
    }

    /// <summary>
    /// The same boundary against a plan the planner itself composed: the supervisor switches the planner on in shadow mode, the
    /// child's day view makes today's plan with a real reason, and the child still reads none. Red when the reader drops the mode.
    /// </summary>
    [Fact]
    public async Task Schattenplan_Des_Planers_Gibt_Keine_Begruendung()
    {
        var s = await SetupAsync();
        var on = await s.Father.PatchAsJsonAsync($"/api/v1/supervisor/children/{s.ChildId}", new
        {
            dailyTasksMin = 1,
            dailyTasksMax = 4,
            dailyNewWordsMin = 2,
            dailyNewWordsMax = 6,
            plannerMode = "Shadow",
        });
        Assert.True(on.IsSuccessStatusCode, await on.Content.ReadAsStringAsync());

        Assert.Null(await ReasonAsync(s));
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        var task = db.DailyTasks.Single(t => t.DailyPlan!.ChildId == s.ChildId && t.PlanPositionId == s.PositionId);
        Assert.NotEqual("", task.Reason);
    }

    /// <summary>
    /// B-644 decision 13 at the reason: the child app shows no error statistics. A stored reason that counts wrong answers and the
    /// subject's share of them reaches the child without those figures; every other part stays. Red when the child reads the
    /// supervisor's text unchanged.
    /// </summary>
    [Fact]
    public async Task Begruendung_Zeigt_Dem_Kind_Keine_Fehlerstatistik()
    {
        var s = await SetupAsync();
        DayPlan(s, PlannerMode.Enforced, Today, reason: "am letzten Lerntag 4 von 6 falsch – eine Stufe leichter (Stufe 2 statt 3); "
            + "Klassenarbeit am 05.12., noch 4 Lerntage; 37 % falsche Antworten im Fach");

        Assert.Equal("Beim letzten Mal war es schwer, heute ist es etwas leichter; Klassenarbeit am 05.12., noch 4 Lerntage",
            await ReasonAsync(s));
    }

    /// <summary>
    /// The child's version reads the parts the rules write, not a copy of their wording: a reason composed by the rules for a failed,
    /// weak position keeps none of its error figures in the child's version. Red when the rules' wording of either part changes and
    /// the child's version no longer recognises it.
    /// </summary>
    [Fact]
    public void Kindfassung_Erkennt_Die_Fehlerteile_Der_Regeln()
    {
        var failed = new PlannerCandidate(1, 1, "Wörter", 1, 1, DueReviews: 0, NewAvailable: 0, WrongYesterday: 4, CorrectYesterday: 2,
            FailedTestYesterday: false, DayStage: 3, EasierStage: 2, Weakness: 0.37);
        var reason = DailyPlanRules.Compose([failed], new PlannerLimits(1, 4, 2, 6), tempo: null).Tasks.Single().Reason;
        Assert.Contains("4 von 6 falsch", reason);
        Assert.Contains("37 % falsche Antworten", reason);

        var child = DailyPlanRules.ChildReason(reason);
        Assert.DoesNotContain("4 von 6", child);
        Assert.DoesNotContain("%", child);
        Assert.Contains("etwas leichter", child);
    }

    /// <summary>
    /// B-1300: the child reads each part in a short sentence and no planner vocabulary - no "Boden", "Deckel", "Tempo", no stage numbers.
    /// Red per part when its sentence is not rewritten (the stored wording stays), and for the unknown part when it is dropped.
    /// </summary>
    [Theory]
    [InlineData("2 neue Karten (Boden 2, noch kein Tempo)", "2 neue Karten")]
    [InlineData("1 neue Karte (Deckel 6, die Klassenarbeit braucht 9 pro Lerntag)", "1 neue Karte")]
    [InlineData("am letzten Lerntag offen geblieben", "Beim letzten Mal ist es liegen geblieben")]
    [InlineData("Test am letzten Lerntag nicht bestanden – keine leichtere Stufe verfügbar", "Beim letzten Mal war es schwer, heute noch einmal üben")]
    [InlineData("Fach laut Stundenplan heute oder morgen", "Das Fach steht heute oder morgen im Stundenplan")]
    [InlineData("aufgefüllt bis zum Boden von 3 Aufgaben", "Weiter in der Reihenfolge des Plans")]
    [InlineData("Klassenarbeit am 05.12., noch 1 Lerntag; etwas Neues vom Planer", "Klassenarbeit am 05.12., noch 1 Lerntag; etwas Neues vom Planer")]
    public void Kindfassung_Erzaehlt_Jeden_Teil_Kurz_Und_Ohne_Planerwoerter(string stored, string expected) =>
        Assert.Equal(expected, DailyPlanRules.ChildReason(stored));

    private void Evaluation(int childId, DateOnly day, int? subjectId, int consolidated) => Write(db =>
        db.DailyEvaluations.Add(new DailyEvaluation
        {
            ChildId = childId,
            Day = day,
            SubjectId = subjectId,
            ConsolidatedWords = consolidated,
            WrongAnswers = 9,
            ErrorKinds = new Dictionary<string, int> { ["Accent"] = 4 },
        }));

    /// <summary>
    /// AK 1, the curve: one point per evaluated day of the window, oldest first, the subjects of a day summed; another child's rows
    /// do not reach it. Red when the curve takes one row per subject instead of the sum, reads another child's rows, or leaves a
    /// day out of the window.
    /// </summary>
    [Fact]
    public async Task Kurve_Summiert_Die_Eigenen_Faecher_Je_Tag()
    {
        var s = await SetupAsync();
        var sibling = await SetupAsync();
        var subjects = (a: new Subject { Name = TestApi.UniqueName("Kurvenfach A") }, b: new Subject { Name = TestApi.UniqueName("Kurvenfach B") });
        Write(db => db.Subjects.AddRange(subjects.a, subjects.b));
        // Evaluated before the rows are written: otherwise the first read would compute these days from (empty) evidence.
        await s.Child.GetAsync($"/api/v1/student/children/{s.ChildId}/progress-curve");
        await sibling.Child.GetAsync($"/api/v1/student/children/{sibling.ChildId}/progress-curve");
        Evaluation(s.ChildId, Today.AddDays(-2), subjects.a.Id, 3);
        Evaluation(s.ChildId, Today.AddDays(-2), subjects.b.Id, 4);
        Evaluation(s.ChildId, Today.AddDays(-1), subjects.a.Id, 1);
        Evaluation(sibling.ChildId, Today.AddDays(-1), subjects.a.Id, 50);

        var curve = await s.Child.GetFromJsonAsync<JsonElement>($"/api/v1/student/children/{s.ChildId}/progress-curve");
        var points = curve.GetProperty("points").EnumerateArray()
            .Select(p => (Day: DateOnly.Parse(p.GetProperty("day").GetString()!), Words: p.GetProperty("consolidatedWords").GetInt32()))
            .ToList();

        Assert.Equal(28, points.Count);
        Assert.Equal(Today.AddDays(-28), points[0].Day);
        Assert.Equal((Today.AddDays(-2), 7), points[^2]);
        Assert.Equal((Today.AddDays(-1), 1), points[^1]);
    }

    /// <summary>
    /// AK 1, the boundary: the curve carries only day and count - no error kinds, no wrong answers - and another child's curve is
    /// out of reach. Red when the response grows a field beyond the two or the ownership filter is missing.
    /// </summary>
    [Fact]
    public async Task Kurve_Zeigt_Nur_Tag_Und_Zahl_Und_Nur_Dem_Eigenen_Kind()
    {
        var s = await SetupAsync();
        var sibling = await SetupAsync();

        var curve = await s.Child.GetFromJsonAsync<JsonElement>($"/api/v1/student/children/{s.ChildId}/progress-curve");
        Assert.Equal(["points"], curve.EnumerateObject().Select(p => p.Name));
        var point = curve.GetProperty("points").EnumerateArray().First();
        Assert.Equal(["day", "consolidatedWords"], point.EnumerateObject().Select(p => p.Name));

        var foreign = await s.Child.GetAsync($"/api/v1/student/children/{sibling.ChildId}/progress-curve");
        Assert.Equal(HttpStatusCode.NotFound, foreign.StatusCode);
        // The supervisor reads the curve of a supervised child, like the other student views.
        Assert.Equal(HttpStatusCode.OK, (await s.Father.GetAsync($"/api/v1/student/children/{s.ChildId}/progress-curve")).StatusCode);
    }
}
