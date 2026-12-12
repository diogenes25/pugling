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
public class VorbereitungObenTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    private const string ChildPin = "5918";

    private sealed record Setup(HttpClient Child, int ChildId, int OrdinaryPositionId, int PreparingPositionId, int PreparingPlanId,
        int PreparingExerciseId);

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
        return new Setup(await TestApi.ChildAsync(factory, childId, ChildPin), childId, posA, posB, planB, exerciseB);
    }

    // The preparation service only makes positions for a test of the plan's subject (B-752), so the test carries it; with
    // `sameSubject: false` it stands for a test moved to another subject after the start (B-1572).
    private void AttachTest(Setup s, KlassenarbeitStatus status, int daysAhead, bool sameSubject = true)
    {
        Write(db =>
        {
            var today = factory.Services.GetRequiredService<LearningDay>().Today;
            var planSubject = db.StudyPlans.Single(p => p.Id == s.PreparingPlanId).SubjectId;
            var k = new Klassenarbeit
            {
                ChildId = s.ChildId,
                Title = "Probe",
                SubjectId = sameSubject ? planSubject : db.Subjects.First(x => x.Id != planSubject).Id,
                ScheduledDate = today.AddDays(daysAhead),
                Status = status,
            };
            db.Klassenarbeiten.Add(k);
            db.SaveChanges();
            db.PlanPositions.Single(p => p.Id == s.PreparingPositionId).SourceKlassenarbeitId = k.Id;
        });
    }

    // The bundle was already in the plan (B-752 makes no position then): a planned test of the plan's subject `daysAhead`
    // from today whose bundle holds plan B's exercise, without any SourceKlassenarbeitId.
    private void BundleTest(Setup s, int daysAhead, bool sameSubject = true) => Write(db =>
    {
        var today = factory.Services.GetRequiredService<LearningDay>().Today;
        var planSubject = db.StudyPlans.Single(p => p.Id == s.PreparingPlanId).SubjectId;
        var k = new Klassenarbeit
        {
            ChildId = s.ChildId,
            Title = "Probe",
            SubjectId = sameSubject ? planSubject : db.Subjects.First(x => x.Id != planSubject).Id,
            ScheduledDate = today.AddDays(daysAhead),
            Status = KlassenarbeitStatus.Planned,
        };
        db.Klassenarbeiten.Add(k);
        db.SaveChanges();
        db.KlassenarbeitExercises.Add(new KlassenarbeitExercise { KlassenarbeitId = k.Id, ExerciseId = s.PreparingExerciseId });
    });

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

    // B-1650, AK 1: the test was moved out of the window (or lost the exercise) and closed the duty yesterday - the position
    // still names the test, but it owes nothing today and must not stand on top. Red when "made" ignores the duty.
    [Fact]
    public async Task A_closed_preparation_position_is_not_lifted()
    {
        var s = await SetupAsync();
        AttachTest(s, KlassenarbeitStatus.Planned, 3);
        Write(db =>
        {
            var pos = db.PlanPositions.Single(p => p.Id == s.PreparingPositionId);
            pos.DutyUntil = factory.Services.GetRequiredService<LearningDay>().Today.AddDays(-1);
            pos.CadenceUntil = GoalCadence.Daily;
        });
        Assert.Equal([s.OrdinaryPositionId, s.PreparingPositionId], await OrderAsync(s));
    }

    // B-1650, AK 2: the test moved to another subject after the position met its goal today - the close keeps today
    // (DutyUntil = today), so the position still carries its daily duty. It prepares nothing in its plan's subject any
    // more. Red when "made" ignores the subject.
    [Fact]
    public async Task A_preparation_position_of_a_test_moved_to_another_subject_is_not_lifted()
    {
        var s = await SetupAsync();
        AttachTest(s, KlassenarbeitStatus.Planned, 3, sameSubject: false);
        Write(db =>
        {
            var pos = db.PlanPositions.Single(p => p.Id == s.PreparingPositionId);
            pos.DutyUntil = factory.Services.GetRequiredService<LearningDay>().Today;
            pos.CadenceUntil = GoalCadence.Daily;
        });
        Assert.Equal([s.OrdinaryPositionId, s.PreparingPositionId], await OrderAsync(s));
    }

    // Review finding of the merge 2026-12-12: a plan and a test both without a subject are not "the same subject" - the
    // bundle half asks for a real subject, the made half does too. Red when "made" compares two nulls as equal.
    [Fact]
    public async Task A_preparation_position_without_any_subject_is_not_lifted()
    {
        var s = await SetupAsync();
        AttachTest(s, KlassenarbeitStatus.Planned, 3);
        Write(db =>
        {
            db.StudyPlans.Single(p => p.Id == s.PreparingPlanId).SubjectId = null;
            var pos = db.PlanPositions.Single(p => p.Id == s.PreparingPositionId);
            db.Klassenarbeiten.Single(k => k.Id == pos.SourceKlassenarbeitId).SubjectId = null;
        });
        Assert.Equal([s.OrdinaryPositionId, s.PreparingPositionId], await OrderAsync(s));
    }

    // Review finding 2026-12-09 (Friedrich's maths test: all bundle exercises were in the plan, nothing was lifted).
    [Fact]
    public async Task A_daily_position_whose_exercise_is_in_an_open_bundle_stands_on_top()
    {
        var s = await SetupAsync();
        BundleTest(s, 3);
        Assert.Equal([s.PreparingPositionId, s.OrdinaryPositionId], await OrderAsync(s));
    }

    [Fact]
    public async Task A_bundle_position_without_a_daily_duty_is_not_lifted()
    {
        var s = await SetupAsync();
        BundleTest(s, 3);
        Write(db => db.PlanPositions.Single(p => p.Id == s.PreparingPositionId).Cadence = GoalCadence.None);
        Assert.Equal([s.OrdinaryPositionId, s.PreparingPositionId], await OrderAsync(s));
    }

    [Fact]
    public async Task A_bundle_test_outside_its_window_does_not_lift()
    {
        var s = await SetupAsync();
        BundleTest(s, 30);
        Assert.Equal([s.OrdinaryPositionId, s.PreparingPositionId], await OrderAsync(s));
    }

    [Fact]
    public async Task A_bundle_test_of_another_subject_does_not_lift()
    {
        var s = await SetupAsync();
        BundleTest(s, 3, sameSubject: false);
        Assert.Equal([s.OrdinaryPositionId, s.PreparingPositionId], await OrderAsync(s));
    }
}
