using System.Text.Json;

namespace Pugling.Contracts.Creator;

// Contract of the type-agnostic catalog view: search, load-for-edit, usage report.
// The type-specific configuration travels along as raw JSON (JsonElement).

/// <summary>
/// Lean hit row of the exercise search (child-neutral catalog). <c>AuthorAdultId</c>/<c>AuthorName</c> carry the
/// attribution of the shared library (<c>null</c> = seeded system exercise); <c>IsOwn</c> = the requesting supervisor
/// may change/delete the exercise.
///
/// The four <c>Default…</c>/<c>RewardPoints</c> values are the creator's <b>recommendations</b>, not settings: the
/// supervisor's form pre-fills from them and stays free to override (B-45). They belong on the lean row rather than
/// only on <see cref="ExerciseDetail"/> because the form pre-fills straight from the search hit - fetching the
/// detail just to read one number would be a round trip per keystroke in the list.
///
/// The <c>SuggestedGoalPoints</c> figure is what a position would actually inherit from <c>RewardPoints</c> -
/// the raw value only when it is plausible, otherwise the model default (B-192). Both travel, and that is the
/// point: the form shows the effective one, while the raw one stays readable for anyone editing the exercise.
/// Deriving the effective figure client-side would copy a server rule, and the copy is what drifts.
///
/// <c>AverageRating</c>/<c>RatingCount</c> are the other creators' verdict (B-12): <c>null</c>/<c>0</c> while
/// nobody has rated. They sit on the lean row because the whole point is to tell proven material apart while
/// browsing - the same reason <c>sort=rating</c> exists.
///
/// <c>ItemCount</c> (B-424) is how many content atoms the exercise holds - vocabulary items, cloze gaps, list entries - so a
/// supervisor sees the size of what he assigns. It is the size of the exercise, not of a round: the per-round limit is
/// <c>DefaultItemCount</c> here and <c>ItemCount</c> on a position, a different figure under a similar name. Its unit is the type's
/// <c>ExerciseTypeManifest.ItemNoun</c>; <c>null</c> where the type has no countable atoms (essay, generated drill), and
/// <c>0</c> only for an exercise that really is empty.
///
/// <c>CanAssign</c> (B-140) says whether the requester may put the exercise into a study plan or class test: it is
/// public, or the requester holds any grant on it, or is an admin - the rule <c>POST …/positions</c> enforces, so a
/// picker can lock a withdrawn exercise before the save fails with <c>exercise_not_executable</c>.
///
/// <c>BuildLevel</c>/<c>BuildTargetExerciseId</c> (B-700): the build path - which target exercise this one is a prerequisite
/// of, and on which level; both <c>null</c> on every other exercise. On the lean row because a unit listing is where the
/// editor finds a prerequisite's possible targets and a target's prerequisites.
///
/// <c>WordCount</c> is the number of words (item rows) of a type that keeps its content in the item table (vocabulary),
/// <c>null</c> for every other type. It is not <c>ItemCount</c>: a vocabulary list asked in direction "both" has two cards per
/// word, while the lower bound on assigning (<c>ExerciseTypeManifest.MinWordsToAssign</c>, B-596) counts words. A picker that
/// compared cards let a three-word "both" list through and the server then refused the position (B-1453).
/// </summary>
public record ExerciseSummary(int Id, int SeriesId, int SeriesUnitId, int? SubjectId, string Type, string Title,
    int? GradeMin, int? GradeMax, SchoolTypes SchoolTypes, string? Source, int? CategoryId, string? CategoryName,
    int? AuthorAdultId, string? AuthorName, bool IsOwn, bool IsOwner, bool ExecutePublic, string? Description,
    bool DefaultUseLeitner, bool DefaultRequireTypedTest, int? DefaultItemCount, int RewardPoints,
    int SuggestedGoalPoints, double? AverageRating, int RatingCount, int? ItemCount, bool CanAssign,
    int? BuildLevel = null, int? BuildTargetExerciseId = null, int? WordCount = null);

/// <summary>
/// Complete, type-spanning view of an exercise including raw config and all metadata –
/// the basis for editing (load config into the type-specific editor; saving goes through
/// the per-type PUT <c>.../textbook-series/{seriesId}/units/{seriesUnitId}/&lt;type&gt;/{id}</c>,
/// where <see cref="SeriesId"/> supplies the route segment the flat cross-catalog view has no other way to know).
///
/// <c>InterestTagIds</c> is the dressing (B-46) - metadata, and this view promises all of it. It stays off
/// <see cref="ExerciseSummary"/> for the reason that row gives about itself: the lean row carries what the
/// supervisor's form pre-fills from, and a dressing pre-fills nothing. The fit filter B-18 will build
/// belongs in the <i>query</i> anyway, not in a list the client scans.
///
/// <c>AverageRating</c>/<c>RatingCount</c>: the same aggregate as on <see cref="ExerciseSummary"/> (B-12).
/// <c>GrammarTopicIds</c> (B-155): the topics the exercise practices, ascending like the dressing - the editor
/// reads them back here and the PUT has to carry them, or the full replacement drops them.
/// <c>CanAssign</c>: the same rule as on <see cref="ExerciseSummary"/> (B-140) - may the requester put the exercise
/// into a study plan or class test? Lets a caller holding only an id (the agent's <c>assign</c>, B-20) refuse it
/// before the first write instead of failing halfway with <c>exercise_not_executable</c>.
/// <c>BookPages</c> (B-588): the textbook page reference; the editor reads it back here, because the PUT replaces it.
/// <c>BuildLevel</c>/<c>BuildTargetExerciseId</c> (B-700): the build path, read back for the same reason.
/// </summary>
public record ExerciseDetail(int Id, int SeriesId, int SeriesUnitId, string SeriesUnitLabel, int? SubjectId, string SubjectName,
    string Type, string Title, int OrderIndex, int RewardPoints, int? GradeMin, int? GradeMax,
    SchoolTypes SchoolTypes, string? Source, int? CategoryId, string? CategoryName,
    SuggestedBonus? SuggestedBonus, int? DefaultStage, int? DefaultItemCount,
    int? AuthorAdultId, string? AuthorName, bool IsOwn, bool IsOwner, bool ExecutePublic, int GrantCount,
    JsonElement Config, string? Description,
    bool DefaultUseLeitner, bool DefaultRequireTypedTest, IReadOnlyList<int> InterestTagIds,
    double? AverageRating, int RatingCount, IReadOnlyList<int> GrammarTopicIds, bool CanAssign = false,
    string? BookPages = null, int? BuildLevel = null, int? BuildTargetExerciseId = null);

/// <summary>A study plan in which an exercise is used as a position.</summary>
public record PlanUsage(int PlanId, string PlanTitle, int ChildId, string ChildName);

/// <summary>A class test to which an exercise is assigned (directly or via a tag).</summary>
public record ClassTestUsage(int Id, string Title, int ChildId, string ChildName);

/// <summary>A milestone of an objective (<c>KeyResult</c>) that points at an exercise.</summary>
/// <param name="ObjectiveId">The objective the milestone belongs to.</param>
/// <param name="ObjectiveTitle">Title of the objective.</param>
/// <param name="KeyResultTitle">Free title of the milestone; <c>null</c> when the supervisor set none.</param>
/// <param name="ChildId">The child whose objective it is.</param>
/// <param name="ChildName">That child's name.</param>
public record GoalUsage(int ObjectiveId, string ObjectiveTitle, string? KeyResultTitle, int ChildId, string ChildName);

/// <summary>
/// Where an exercise is used. <see cref="Plans"/>, <see cref="ClassTests"/> and <see cref="Goals"/> only name resources
/// of the caller's <b>own</b> children – other supervisors' children must not show up here.
/// </summary>
/// <param name="Plans">Study plans of own children in which the exercise is used as a position.</param>
/// <param name="ClassTests">Class tests of own children (assigned directly or via a tag).</param>
/// <param name="Goals">
/// Objective milestones of own children that point at this exercise. They block deleting it like a position does, so
/// a display without them promised "deletable" for an exercise the delete refuses (B-409). Milestones on a whole unit
/// are not listed: they do not reference the exercise and do not block its deletion.
/// </param>
/// <param name="OtherLearnersCount">
/// How many <b>different children</b> use the exercise whom the caller <b>does not supervise</b> – just the
/// number, without names. Two reasons. Without it the lists report "nowhere" while deletion fails with
/// <c>409 exercise_in_use</c> – a contradiction the author cannot resolve (remark 14). And for a
/// <b>creator without own children</b> (a teacher, or an AI creator app), both lists are permanently empty:
/// this number is then not the footnote but the only answer to their actual question – is my material being used?
/// It counts <b>children</b>, not usage sites: three positions in the same child's plans
/// are one user. The basis is the FK-relevant usages that also block deletion – a class test only
/// collected via a tag does not prevent it and is therefore not counted.
/// </param>
public record UsageResponse(
    IReadOnlyList<PlanUsage> Plans, IReadOnlyList<ClassTestUsage> ClassTests, IReadOnlyList<GoalUsage> Goals,
    int OtherLearnersCount);
