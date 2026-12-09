using Microsoft.AspNetCore.Mvc.Testing;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1563 part 2: a position that prepares a still-planned class test stands on top of the child's day, so the rehearsal
/// is what "next" points at. The order is the server's (the client groups by subject and keeps it). Plan A is older and
/// holds an ordinary position, plan B holds the preparation position: without the rule A's position would come first.
/// </summary>
public class VorbereitungObenTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private const string ChildPin = "5918";

    private sealed record Setup(HttpClient Child, int ChildId, int OrdinaryPositionId, int PreparingPositionId, int PreparingPlanId);

    private async Task<Setup> SetupAsync()
    {
        var father = await TestApi.AdultAsync(factory);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Probe-Kind"), pin = ChildPin }));
        var words = new[] { ("cat", "Katze"), ("dog", "Hund"), ("sun", "Sonne") };
        var exerciseA = await TestApi.CreateLongVocabExerciseAsync(factory, father, "en", "de", words);
        var exerciseB = await TestApi.CreateLongVocabExerciseAsync(factory, father, "en", "de", words);
        var (planA, posA) = TestApi.SeedLeitnerPosition(factory, exerciseA, (int)TestStage.FreeText, childId: childId);
        var (planB, posB) = TestApi.SeedLeitnerPosition(factory, exerciseB, (int)TestStage.FreeText, childId: childId);
        Write(db =>
        {
            var a = db.StudyPlans.Single(p => p.Id == planA);
            var b = db.StudyPlans.Single(p => p.Id == planB);
            // Plan A is the older one, so it leads the day when nothing prepares a test.
            a.StartDate = b.StartDate.AddDays(-1);
        });
        return new Setup(await TestApi.ChildAsync(factory, childId, ChildPin), childId, posA, posB, planB);
    }

    private void AttachTest(Setup s, KlassenarbeitStatus status, int daysAhead)
    {
        Write(db =>
        {
            var today = factory.Services.GetRequiredService<LearningDay>().Today;
            var k = new Klassenarbeit
            {
                ChildId = s.ChildId,
                Title = "Probe",
                ScheduledDate = today.AddDays(daysAhead),
                Status = status,
            };
            db.Klassenarbeiten.Add(k);
            db.SaveChanges();
            db.PlanPositions.Single(p => p.Id == s.PreparingPositionId).SourceKlassenarbeitId = k.Id;
        });
    }

    private void Write(Action<PuglingDbContext> change)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        change(db);
        db.SaveChanges();
    }

    private static async Task<int[]> OrderAsync(Setup s)
    {
        var json = await s.Child.GetFromJsonAsync<JsonElement>($"/api/v1/student/children/{s.ChildId}/today");
        return json.GetProperty("positions").EnumerateArray().Select(p => p.GetProperty("positionId").GetInt32()).ToArray();
    }

    [Fact]
    public async Task Without_a_class_test_the_day_keeps_the_plan_order()
    {
        var s = await SetupAsync();
        Assert.Equal([s.OrdinaryPositionId, s.PreparingPositionId], await OrderAsync(s));
    }

    [Fact]
    public async Task A_position_preparing_a_planned_test_stands_on_top()
    {
        var s = await SetupAsync();
        AttachTest(s, KlassenarbeitStatus.Planned, 3);
        Assert.Equal([s.PreparingPositionId, s.OrdinaryPositionId], await OrderAsync(s));
    }

    [Fact]
    public async Task A_test_that_was_written_no_longer_lifts_its_position()
    {
        var s = await SetupAsync();
        AttachTest(s, KlassenarbeitStatus.Written, 3);
        Assert.Equal([s.OrdinaryPositionId, s.PreparingPositionId], await OrderAsync(s));
    }

    [Fact]
    public async Task A_test_dated_today_is_no_longer_ahead_and_does_not_lift()
    {
        var s = await SetupAsync();
        AttachTest(s, KlassenarbeitStatus.Planned, 0);
        Assert.Equal([s.OrdinaryPositionId, s.PreparingPositionId], await OrderAsync(s));
    }

    [Fact]
    public async Task A_cancelled_test_does_not_lift_its_position()
    {
        var s = await SetupAsync();
        AttachTest(s, KlassenarbeitStatus.Cancelled, 3);
        Assert.Equal([s.OrdinaryPositionId, s.PreparingPositionId], await OrderAsync(s));
    }
}
