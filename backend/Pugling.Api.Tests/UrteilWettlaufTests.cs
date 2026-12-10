using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Data;
using Pugling.Api.Models;

namespace Pugling.Api.Tests;

/// <summary>
/// B-971: two supervisors judging the same feedback at once. The race cannot be timed in-process, so each case sets the
/// stale state directly: it loads the entry, another scope changes the row, then the judgement runs with the loaded entry.
/// Each case runs on its own child.
/// </summary>
public class UrteilWettlaufTests(PuglingWebAppFactory factory) : IClassFixture<PuglingWebAppFactory>
{
    private sealed record Kid(HttpClient Child, int ChildId, int PlanId, int PositionId)
    {
        public string FeedbackUrl => $"/api/v1/student/study-plans/{PlanId}/positions/{PositionId}/feedback";
    }

    private async Task<Kid> KidAsync()
    {
        var father = await TestApi.AdultAsync(factory);
        var childId = await TestApi.IdAsync(await father.PostAsJsonAsync("/api/v1/supervisor/children",
            new { name = TestApi.UniqueName("Urteil"), pin = "4713" }));
        var exerciseId = await TestApi.CreateVocabExerciseAsync(father);
        var (planId, positionId) = TestApi.SeedLeitnerPosition(factory, exerciseId, (int)TestStage.FreeText, childId: childId);
        return new Kid(await TestApi.ChildAsync(factory, childId, "4713"), childId, planId, positionId);
    }

    private T WithDb<T>(Func<PuglingDbContext, T> body)
    {
        using var scope = factory.Services.CreateScope();
        return body(scope.ServiceProvider.GetRequiredService<PuglingDbContext>());
    }

    // A completed test of the child yesterday with a wrongly graded answer to card 0 - what a "justified" corrects.
    private int SeedWrongTest(Kid k) => WithDb(db =>
    {
        var day = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-1);
        var attempt = new TestAttempt
        {
            StudyPlanId = k.PlanId,
            PlanPositionId = k.PositionId,
            Day = day,
            StageValue = (int)TestStage.FreeText,
            Graded = true,
            StartedAt = day.ToDateTime(new TimeOnly(10, 0), DateTimeKind.Utc),
            CompletedAt = day.ToDateTime(new TimeOnly(10, 5), DateTimeKind.Utc),
            TotalItems = 2,
            CorrectItems = 1,
            ScorePercent = 50,
            Passed = false,
            Order = [0, 1],
            Cursor = 2,
            Results =
            [
                new TestItemResult { ItemIndex = 0, StageValue = (int)TestStage.FreeText, GivenAnswer = "hallö", WasCorrect = false },
                new TestItemResult { ItemIndex = 1, StageValue = (int)TestStage.FreeText, GivenAnswer = "tschüss", WasCorrect = true },
            ],
        };
        db.TestAttempts.Add(attempt);
        db.SaveChanges();
        return attempt.Id;
    });

    private static async Task<int> ReportAsync(Kid k)
    {
        var res = await k.Child.PostAsJsonAsync(k.FeedbackUrl, new { reasons = new[] { "TooStrict" }, itemIndex = 0 });
        Assert.True(res.IsSuccessStatusCode, $"{(int)res.StatusCode}: {await res.Content.ReadAsStringAsync()}");
        return (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("ids")[0].GetInt32();
    }

    // Another supervisor's judgement, landed after this one read the entry.
    private void JudgedMeanwhile(int feedbackId, FeedbackOutcome outcome) => WithDb(db =>
        db.ExerciseFeedbacks.Where(f => f.Id == feedbackId).ExecuteUpdate(s => s
            .SetProperty(f => f.Status, FeedbackStatus.Done).SetProperty(f => f.Outcome, outcome)));

    // Judges with an entry read before JudgedMeanwhile; returns what the judgement threw, if anything.
    private async Task<Exception?> JudgeStaleAsync(int feedbackId, FeedbackOutcome outcome, FeedbackOutcome meanwhile)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
        var entry = await db.ExerciseFeedbacks.SingleAsync(f => f.Id == feedbackId);
        Assert.Null(ExerciseFeedbackService.CheckChange(entry, FeedbackStatus.Done, outcome, null, 1));
        JudgedMeanwhile(feedbackId, meanwhile);
        return await Record.ExceptionAsync(() => scope.ServiceProvider.GetRequiredService<FeedbackCorrectionService>()
            .JudgeAsync(entry, FeedbackStatus.Done, outcome, null, 1, CancellationToken.None));
    }

    private ExerciseFeedback Row(int id) => WithDb(db => db.ExerciseFeedbacks.AsNoTracking().Single(f => f.Id == id));

    /// <summary>
    /// AK 1: "rejected" on a state read before another supervisor judged "justified" is not written - the conflict surfaces
    /// (409 in the controller) and the entry keeps the judgement its booked correction stands under. The entry was done
    /// without a judgement before, so only the judgement tells the states apart. Red if the write runs without the condition
    /// on the read judgement (the entry would show "rejected").
    /// </summary>
    [Fact]
    public async Task Abgewiesen_Auf_Veraltetem_Stand_Ueberschreibt_Berechtigt_Nicht()
    {
        var k = await KidAsync();
        SeedWrongTest(k);
        var id = await ReportAsync(k);
        // Done without a judgement before: read and meanwhile state then differ only in the judgement.
        WithDb(db => db.ExerciseFeedbacks.Where(f => f.Id == id).ExecuteUpdate(s => s.SetProperty(f => f.Status, FeedbackStatus.Done)));

        var thrown = await JudgeStaleAsync(id, FeedbackOutcome.Rejected, meanwhile: FeedbackOutcome.Justified);

        Assert.IsType<DbUpdateConcurrencyException>(thrown);
        Assert.Equal((FeedbackStatus.Done, (FeedbackOutcome?)FeedbackOutcome.Justified), (Row(id).Status, Row(id).Outcome));
    }

    /// <summary>
    /// AK 2: "justified" on a state read before another supervisor judged "rejected" books nothing - no correction trail on
    /// the attempt, the child's stamp untouched - and the entry stays rejected. Red if the condition is checked after the
    /// booking (or not at all). That the check sits inside the booking's transaction cannot be measured in-process.
    /// </summary>
    [Fact]
    public async Task Berechtigt_Auf_Veraltetem_Stand_Bucht_Nichts()
    {
        var k = await KidAsync();
        var attemptId = SeedWrongTest(k);
        var id = await ReportAsync(k);
        Assert.NotNull(Row(id).TestItemResultId);
        var stamp = WithDb(db => db.Children.AsNoTracking().Single(c => c.Id == k.ChildId).ConcurrencyStamp);

        var thrown = await JudgeStaleAsync(id, FeedbackOutcome.Justified, meanwhile: FeedbackOutcome.Rejected);

        Assert.IsType<DbUpdateConcurrencyException>(thrown);
        Assert.Equal((FeedbackOutcome?)FeedbackOutcome.Rejected, Row(id).Outcome);
        Assert.Null(WithDb(db => db.TestAttempts.AsNoTracking().Single(t => t.Id == attemptId).CorrectedItems));
        Assert.Equal(stamp, WithDb(db => db.Children.AsNoTracking().Single(c => c.Id == k.ChildId).ConcurrencyStamp));
    }

    /// <summary>
    /// AK 3 (the condition does not hit an undisturbed judgement): without a rival the same calls land - "justified" books the
    /// correction. Red if the condition compares against the new instead of the read state (every judgement would conflict).
    /// </summary>
    [Fact]
    public async Task Ohne_Gegenspieler_Landet_Das_Urteil()
    {
        var k = await KidAsync();
        var attemptId = SeedWrongTest(k);
        var id = await ReportAsync(k);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            var entry = await db.ExerciseFeedbacks.SingleAsync(f => f.Id == id);
            await scope.ServiceProvider.GetRequiredService<FeedbackCorrectionService>()
                .JudgeAsync(entry, FeedbackStatus.Done, FeedbackOutcome.Justified, null, 1, CancellationToken.None);
        }

        Assert.Equal((FeedbackOutcome?)FeedbackOutcome.Justified, Row(id).Outcome);
        Assert.Equal(1, WithDb(db => db.TestAttempts.AsNoTracking().Single(t => t.Id == attemptId).CorrectedItems));
    }

    /// <summary>
    /// AK 1, the status alone: an entry read as done without a judgement, opened again by the other supervisor meanwhile -
    /// a stale "justified" must not book onto the now open report. Red if the condition checks only the judgement (both
    /// states carry none).
    /// </summary>
    [Fact]
    public async Task Berechtigt_Auf_Inzwischen_Wieder_Geoeffneter_Meldung_Bucht_Nichts()
    {
        var k = await KidAsync();
        var attemptId = SeedWrongTest(k);
        var id = await ReportAsync(k);
        WithDb(db => db.ExerciseFeedbacks.Where(f => f.Id == id).ExecuteUpdate(s => s.SetProperty(f => f.Status, FeedbackStatus.Done)));

        Exception? thrown;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
            var entry = await db.ExerciseFeedbacks.SingleAsync(f => f.Id == id);
            WithDb(other => other.ExerciseFeedbacks.Where(f => f.Id == id)
                .ExecuteUpdate(s => s.SetProperty(f => f.Status, FeedbackStatus.Open)));
            thrown = await Record.ExceptionAsync(() => scope.ServiceProvider.GetRequiredService<FeedbackCorrectionService>()
                .JudgeAsync(entry, FeedbackStatus.Done, FeedbackOutcome.Justified, null, 1, CancellationToken.None));
        }

        Assert.IsType<DbUpdateConcurrencyException>(thrown);
        Assert.Equal((FeedbackStatus.Open, (FeedbackOutcome?)null), (Row(id).Status, Row(id).Outcome));
        Assert.Null(WithDb(db => db.TestAttempts.AsNoTracking().Single(t => t.Id == attemptId).CorrectedItems));
    }
}

