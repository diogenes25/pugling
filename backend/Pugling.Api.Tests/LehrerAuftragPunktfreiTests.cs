using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1761 AK 2: a teacher-assigned position pays no coins of any kind, although the repetition base (<c>max(2, 8 - box)</c>)
/// is not configurable per position. Own fixture: the cases freeze the shared test clock.
/// </summary>
public class LehrerAuftragPunktfreiTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    private static readonly (string, string)[] Words = [("école", "Schule"), ("forêt", "Wald")];

    private int Coins()
    {
        using var scope = factory.Services.CreateScope();
        return scope.ServiceProvider.GetRequiredService<PuglingDbContext>().ChildPointsEntries.Where(e => e.ChildId == 1).Sum(e => e.Amount);
    }

    private async Task<(HttpClient Child, int PlanId, int PositionId)> PreparedPositionAsync(HttpClient father, bool assignment)
    {
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father, Words);
        var (planId, positionId) = TestApi.SeedLeitnerPosition(factory, exerciseId, (int)TestStage.FreeText);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        var today = DateOnly.FromDateTime(factory.Clock.GetUtcNow().UtcDateTime);
        var plan = db.StudyPlans.Single(p => p.Id == planId);
        plan.StartDate = today.AddDays(-30);
        plan.EndDate = today.AddDays(30);
        // Introduced a month ago and already paid for once: past the ladder deadline, so the card is asked typed and
        // pays repetition only - the very base this story must switch off.
        foreach (var prog in db.PositionItemProgress.Where(p => p.PlanPositionId == positionId))
        {
            prog.Box = 1;
            prog.DueOn = today;
            prog.IntroducedAt = today.AddDays(-30);
            prog.NewBonusPaidAt = factory.Clock.GetUtcNow().UtcDateTime.AddDays(-30);
        }
        if (assignment)
        {
            var teacher = new Adult { Name = TestApi.UniqueName("Lehrerin") };
            var exercise = db.Exercises.Single(e => e.Id == exerciseId);
            var unit = db.SeriesUnits.Single(u => u.Id == exercise.SeriesUnitId);
            var subjectId = db.TextbookSeries.Where(s => s.Id == unit.SeriesId).Select(s => s.SubjectId).Single()!.Value;
            var cls = new TeacherClass { Teacher = teacher, Name = "7b", JoinCode = TestApi.UniqueName("C").ToUpperInvariant() };
            var a = new TeacherAssignment { Class = cls, SeriesUnitId = unit.Id, SubjectId = subjectId, DueDate = today.AddDays(5) };
            a.Positions.Add(new AssignmentPosition { ChildId = 1, PlanPositionId = positionId });
            db.TeacherAssignments.Add(a);
        }
        db.SaveChanges();
        return (await TestApi.ChildAsync(factory), planId, positionId);
    }

    /// <summary>
    /// Same exercise, same box, same typed right answer: the ordinary position pays, the assignment position books nothing.
    /// Red when the assignment check is missing (the base would book) or when it also silences the ordinary position.
    /// </summary>
    [Fact]
    public async Task Auftragsposition_Zahlt_Nichts_Die_Gewoehnliche_Schon()
    {
        factory.Clock.FreezeAt(new DateTimeOffset(DateTime.UtcNow.Date.AddHours(12), TimeSpan.Zero));
        var father = await TestApi.AdultAsync(factory);

        var (child, planId, positionId) = await PreparedPositionAsync(father, assignment: false);
        var before = Coins();
        var paid = await ReviewAsync(child, planId, positionId, "école");
        Assert.True(paid.GetProperty("awarded").GetInt32() > 0);
        Assert.True(Coins() > before);

        var (child2, planId2, positionId2) = await PreparedPositionAsync(father, assignment: true);
        before = Coins();
        var free = await ReviewAsync(child2, planId2, positionId2, "école");
        Assert.True(free.GetProperty("wasCorrect").GetBoolean());
        Assert.Equal(0, free.GetProperty("awarded").GetInt32());
        Assert.Equal(before, Coins());
    }

    private static async Task<JsonElement> ReviewAsync(HttpClient child, int planId, int positionId, string answer)
    {
        var session = await TestApi.StartPositionSessionAsync(child, planId, positionId);
        var res = await TestApi.PositionReviewAsync(child, planId, positionId, session, 0, givenAnswer: answer);
        Assert.True(res.IsSuccessStatusCode, await res.Content.ReadAsStringAsync());
        return await res.Content.ReadFromJsonAsync<JsonElement>();
    }
}
