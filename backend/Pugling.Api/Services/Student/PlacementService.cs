using Microsoft.EntityFrameworkCore;
using Pugling.Api.Data;
using Pugling.Api.Errors;
using Pugling.Api.Models;

namespace Pugling.Api.Services.Student;

/// <summary>
/// The placement test of a vocabulary position (B-587): one typed test over a sample of the list, before anything of it is
/// introduced. A word typed right cold counts as known - it starts in a higher Leitner box and neither costs the daily dose nor
/// comes back as a learn card, but it returns in the repetition. It pays no coins (a test that paid would reward guessing) and
/// counts for no duty or goal. Once per position: the first sitting shows the solutions.
/// </summary>
public class PlacementService(PuglingDbContext db, PositionPlayService play, ExtraTrainingService extras, ExercisePreviewService grader,
    TimeProvider time, LearningDay learningDay)
{
    /// <summary>At most this many words are asked: a placement test must not be longer than a practice round.</summary>
    public const int SampleSize = 20;

    /// <summary>The Leitner box a word typed right cold starts in.</summary>
    public const int StartBox = 3;

    private record Setup(PlanPosition Pos, Exercise Exercise, IExerciseType Type, IReadOnlyList<ContentItem> Items, IReadOnlyList<int> Sample);

    /// <summary>The cards of the test, or <c>placement_unavailable</c>.</summary>
    public async Task<ExtraTrainingService.Outcome<ExtraRunResponse>> StartAsync(PlanPosition pos, CancellationToken ct)
    {
        var setup = await SetupAsync(pos, ct);
        if (setup.Error is { } error) return ExtraTrainingService.Outcome<ExtraRunResponse>.Fail(ApiErrors.PlacementUnavailable, error);
        var s = setup.Value!;
        var run = new ExtraTrainingRun { Id = pos.Id, ChildId = 0, ExerciseId = s.Exercise.Id, Form = ExtraForm.Typed, Stage = (int)TestStage.FreeText };
        var response = extras.BuildRun(run, s.Exercise, s.Type, s.Items, 0);
        var asked = s.Sample.ToHashSet();
        return new ExtraTrainingService.Outcome<ExtraRunResponse>(response with
        {
            RunId = 0,
            CoinsPerHit = 0,
            CoinsLeftToday = 0,
            Cards = [.. response.Cards.Where(c => asked.Contains(c.ItemIndex)).Select(c => c with { CoinsPerHit = 0 })],
        });
    }

    /// <summary>Grades the sample, marks the hits as known and consumes the test. The caller need not save.</summary>
    public async Task<ExtraTrainingService.Outcome<ExtraRunResult>> CheckAsync(PlanPosition pos, IReadOnlyList<ExtraAnswer> answers,
        CancellationToken ct)
    {
        var setup = await SetupAsync(pos, ct);
        if (setup.Error is { } error) return ExtraTrainingService.Outcome<ExtraRunResult>.Fail(ApiErrors.PlacementUnavailable, error);
        var s = setup.Value!;
        var asked = s.Sample.ToHashSet();
        var given = answers.Where(a => asked.Contains(a.ItemIndex)).GroupBy(a => a.ItemIndex).Select(g => g.First()).ToList();
        // Typed only: a claimed "I knew it" is no proof, and a missing answer is a wrong one.
        var graded = await grader.CheckAsync(s.Exercise,
            [.. given.Select(a => new PreviewAnswer(a.ItemIndex, a.GivenAnswer, null, a.GivenParts))], (int)TestStage.FreeText, ct);
        if (graded is null)
            return ExtraTrainingService.Outcome<ExtraRunResult>.Fail(ApiErrors.NotFound, "The exercise has no content to grade any more.");

        var today = learningDay.Today;
        var now = time.GetUtcNow().UtcDateTime;
        var intervals = play.BoxIntervals(s.Pos);
        var hits = graded.Items.Where(i => i.WasCorrect && asked.Contains(i.ItemIndex)).Select(i => i.ItemIndex).Distinct().ToList();
        foreach (var index in hits)
        {
            var prog = await play.ProgressForAsync(s.Pos, today, index, ct);
            if (prog.IntroducedAt is not null) continue;
            // The day before: a known word must not count against today's dose, and an imprint stamped today would call it back.
            prog.IntroducedAt = today.AddDays(-1);
            prog.ImprintedAt = today.AddDays(-1);
            prog.Box = StartBox;
            prog.DueOn = today.AddDays(intervals[Math.Min(StartBox, intervals.Count - 1)]);
            prog.ReviewCount = 1;
            prog.LastReviewedAt = now;
            // No new-content bonus for a word the child knew already (B-535).
            prog.NewBonusPaidAt = now;
        }
        s.Pos.PlacedOn = today;
        await db.SaveChangesAsync(ct);

        return new ExtraTrainingService.Outcome<ExtraRunResult>(new ExtraRunResult(0, ExtraForm.Typed, s.Sample.Count, hits.Count, 0,
            false, 0, null,
            [.. graded.Items.Select(i => new ExtraItemOutcome(i.ItemIndex, i.Prompt, i.Expected, i.GivenAnswer, i.WasCorrect, i.GapIndex,
                i.FieldResults))],
            0, 0, 0));
    }

    private async Task<(Setup? Value, string? Error)> SetupAsync(PlanPosition pos, CancellationToken ct)
    {
        if (pos.PlacedOn is not null) return (null, "The placement test was taken already.");
        if (pos.Exercise is not { Type: ExerciseTypeKeys.Vocabulary } exercise || pos.CurrentBuildLevel is not null || pos.Remediation)
            return (null, "Only a plain vocabulary position takes a placement test.");
        if (play.TypeOf(exercise) is not { } type) return (null, "The exercise type is unknown.");
        // Once a word is introduced the position is under way: the test is for the start of a list.
        if (await db.PositionItemProgress.AnyAsync(p => p.PlanPositionId == pos.Id && p.IntroducedAt != null, ct))
            return (null, "Words of this position are introduced already.");
        var items = await play.ItemsOfAsync(pos, learningDay.Today, ct: ct);
        if (items.Count == 0) return (null, "The exercise has no content.");
        // A fixed sample per position: a reload shows the same words, and the check grades the same ones.
        var rng = new Random(pos.Id);
        var sample = items.Select(i => i.Index).OrderBy(_ => rng.Next()).Take(SampleSize).Order().ToList();
        return (new Setup(pos, exercise, type, items, sample), null);
    }
}
