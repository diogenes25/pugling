using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// B-781: the learning time of a day is what answers carry - per round the gap from its start to the first answer and from
/// each answer to the next, every gap capped at a minute - and the child's start page and the supervisor's evaluation show
/// the same figure. Each case names the change that turns it red.
/// </summary>
public class LernzeitTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    private static DateTime At(DateTime start, int seconds) => start.AddSeconds(seconds);

    /// <summary>
    /// The gap rule on its own: a gap of 20 s counts 20, one of 200 s counts the cap, a gap of 10 s counts 10; the start of the
    /// round is the first gap. Red if the cap goes (230), the start is not a gap (40) or the pause counts in full.
    /// </summary>
    [Fact]
    public void Luecken_Zwischen_Antworten_Zaehlen_Gedeckelt()
    {
        var start = new DateTime(2026, 12, 14, 9, 0, 0, DateTimeKind.Utc);
        Assert.Equal(20 + DailyEvaluationService.MaxSecondsBetweenAnswers + 10,
            DailyEvaluationService.ActiveSeconds(start, [At(start, 20), At(start, 220), At(start, 230)]));
        // Out of order in the list: the gaps follow the clock.
        Assert.Equal(90, DailyEvaluationService.ActiveSeconds(start, [At(start, 230), At(start, 20), At(start, 220)]));
        Assert.Equal(0, DailyEvaluationService.ActiveSeconds(start, []));
    }

    private async Task<(HttpClient Father, int ChildId, int PlanId, int PositionId, DateOnly Day)> SetupAsync()
    {
        var father = await TestApi.AdultAsync(factory);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Lernzeit-Kind"), pin = "9541" }));
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father);
        var (planId, positionId) = TestApi.SeedLeitnerPosition(factory, exerciseId, (int)TestStage.FreeText, childId: childId);
        var today = await father.GetFromJsonAsync<JsonElement>($"/api/v1/student/children/{childId}/today");
        return (father, childId, planId, positionId, DateOnly.Parse(today.GetProperty("day").GetString()!));
    }

    private void Write(Action<PuglingDbContext> change)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        change(db);
        db.SaveChanges();
    }

    private static async Task<int> LearnedAsync(HttpClient father, int childId) =>
        (await father.GetFromJsonAsync<JsonElement>($"/api/v1/student/children/{childId}/today")).GetProperty("learnedSeconds").GetInt32();

    private static async Task<int> EvaluatedAsync(HttpClient father, int childId) =>
        (await father.GetFromJsonAsync<JsonElement>($"/api/v1/supervisor/children/{childId}/evaluations"))
        .EnumerateArray().Where(r => r.GetProperty("live").GetBoolean()).Sum(r => r.GetProperty("practicedSeconds").GetInt32());

    /// <summary>
    /// AK 1 and AK 2: two rounds today - one with answers after 20 s, after a pause of ten minutes and after 10 s more (20 + 60 +
    /// 10), one with a heartbeat of 500 s and no answer (0) - give 90 seconds, on the child's start page and in the supervisor's
    /// live row alike. Red if the heartbeat is read (590), if the cap goes (~630) or if one side keeps another definition.
    /// </summary>
    [Fact]
    public async Task Lernzeit_Zaehlt_Antworten_Nicht_Die_Offene_Seite_Fuer_Kind_Und_Vater_Gleich()
    {
        var (father, childId, planId, positionId, day) = await SetupAsync();
        var start = day.ToDateTime(new TimeOnly(12, 0), DateTimeKind.Utc);
        Write(db =>
        {
            var answered = new PracticeSession { StudyPlanId = planId, PlanPositionId = positionId, Day = day, StartedAt = start, ActiveSeconds = 5 };
            db.PracticeSessions.Add(answered);
            foreach (var seconds in new[] { 20, 620, 630 })
                db.ReviewEvents.Add(new ReviewEvent { PracticeSession = answered, WasCorrect = true, At = At(start, seconds) });
            db.PracticeSessions.Add(new PracticeSession
            {
                StudyPlanId = planId,
                PlanPositionId = positionId,
                Day = day,
                StartedAt = start.AddHours(1),
                ActiveSeconds = 500,
            });
        });

        Assert.Equal(90, await LearnedAsync(father, childId));
        Assert.Equal(90, await EvaluatedAsync(father, childId));
    }
}
