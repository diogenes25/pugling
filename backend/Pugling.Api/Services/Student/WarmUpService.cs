using Microsoft.EntityFrameworkCore;
using Pugling.Api.Data;
using Pugling.Api.Errors;
using Pugling.Api.Models;

namespace Pugling.Api.Services.Student;

/// <summary>
/// The warm-up of tomorrow's lesson (B-3200): the exercise named as <c>prep</c> in the day preview (B-2300), played on its own -
/// outside every position and outside the bonus training. It pays no coins, books nothing and writes no learning state
/// (B-2302 decision 1): a warm-up that bought Leitner progress or coins would invite farming, and it is no duty.
/// <para>
/// Stateless on purpose: no run row, so no migration and nothing to resume - the cards are shuffled by a seed of exercise and
/// day, and the check recomputes the form from the exercise alone. The form is the first one of the bonus training (a vocabulary
/// list starts as flash cards; every other exercise plays its checked stage), so a warm-up asks what the bonus asks first.
/// </para>
/// </summary>
public class WarmUpService(PuglingDbContext db, DayPreviewService dayPreview, ExtraTrainingService extras,
    ExerciseContentResolver content, ExercisePreviewService grader, ExerciseTypeRegistry registry, LearningDay learningDay)
{
    /// <summary>The run id of a warm-up: it has no row, so every client keys its local state on this one.</summary>
    public const int NoRunId = 0;

    /// <summary>Cards of the warm-up, or an error when the exercise is not tomorrow's prep of this child.</summary>
    public async Task<ExtraTrainingService.Outcome<ExtraRunResponse>> StartAsync(int childId, int exerciseId, CancellationToken ct)
    {
        if (await PlanAsync(childId, exerciseId, ct) is not { } plan)
            return ExtraTrainingService.Outcome<ExtraRunResponse>.Fail(ApiErrors.NotFound,
                "The exercise is not a warm-up for tomorrow.");
        // The seed names exercise and day, not a run: a reload shows the same order, and tomorrow's differs.
        var seed = HashCode.Combine(exerciseId, learningDay.Today.DayNumber) & int.MaxValue;
        var run = new ExtraTrainingRun { Id = seed, ChildId = childId, ExerciseId = exerciseId, Form = plan.Form, Stage = plan.Stage };
        var response = extras.BuildRun(run, plan.Exercise, plan.Type, plan.Items, 0);
        // Coins are zero on every card and for the run: the client reads "pays nothing" from these, not from a flag.
        return new ExtraTrainingService.Outcome<ExtraRunResponse>(response with
        {
            RunId = NoRunId,
            CoinsPerHit = 0,
            CoinsLeftToday = 0,
            Cards = [.. response.Cards.Select(c => c with { CoinsPerHit = 0 })],
        });
    }

    /// <summary>Grades the answers of a warm-up. Nothing is booked; a repeat check answers the same.</summary>
    public async Task<ExtraTrainingService.Outcome<ExtraRunResult>> CheckAsync(int childId, int exerciseId,
        IReadOnlyList<ExtraAnswer> answers, CancellationToken ct)
    {
        if (await PlanAsync(childId, exerciseId, ct) is not { } plan)
            return ExtraTrainingService.Outcome<ExtraRunResult>.Fail(ApiErrors.NotFound, "The exercise is not a warm-up for tomorrow.");
        var graded = await grader.CheckAsync(plan.Exercise,
            [.. answers.Select(a => new PreviewAnswer(a.ItemIndex, a.GivenAnswer, a.WasKnown, a.GivenParts))], plan.Stage, ct);
        if (graded is null)
            return ExtraTrainingService.Outcome<ExtraRunResult>.Fail(ApiErrors.NotFound, "The exercise has no content to grade any more.");
        return new ExtraTrainingService.Outcome<ExtraRunResult>(new ExtraRunResult(NoRunId, plan.Form, graded.Total, graded.Correct, 0,
            false, 0, null,
            [.. graded.Items.Select(i => new ExtraItemOutcome(i.ItemIndex, i.Prompt, i.Expected, i.GivenAnswer, i.WasCorrect, i.GapIndex,
                i.FieldResults))],
            0, 0, 0));
    }

    private record Plan(Exercise Exercise, IExerciseType Type, IReadOnlyList<ContentItem> Items, ExtraForm Form, int Stage);

    // Only the prep of tomorrow's lessons (the evening before) or of today's (the morning of) may be played: the preview is the
    // single source of what a warm-up is.
    private async Task<Plan?> PlanAsync(int childId, int exerciseId, CancellationToken ct)
    {
        var offered = (await dayPreview.TomorrowAsync(childId, ct)).Lessons.Any(l => l.Prep?.ExerciseId == exerciseId)
            || (await dayPreview.TodayAsync(childId, ct)).Lessons.Any(l => l.Prep?.ExerciseId == exerciseId);
        if (!offered) return null;
        var exercise = await db.Exercises.AsNoTracking().FirstOrDefaultAsync(e => e.Id == exerciseId, ct);
        if (exercise is null || registry.ByKey(exercise.Type) is not { } type) return null;
        var items = await content.ItemsOfAsync(exercise, ct: ct);
        if (items.Count == 0) return null;
        return extras.FormFor(exercise, type, !ExtraTrainingService.IsFixedForm(exercise), items, 0) is var (form, stage)
            ? new Plan(exercise, type, items, form, stage) : null;
    }
}
