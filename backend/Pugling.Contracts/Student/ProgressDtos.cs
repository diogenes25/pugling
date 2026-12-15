using Pugling.Contracts.Shared;

namespace Pugling.Contracts.Student;

// Contract of the child's views on its own progress: daily mission and runtime history of a study plan,
// plus the cross-plan vocabulary progress (per item, per word, with answer history).

/// <summary>Daily mission: the plan overview plus today's rollup over its positions.</summary>
public record OverviewResponse(int PlanId, string Title, DateOnly StartDate, DateOnly? EndDate, bool Active,
    int CurrentStreak, DayOverview Today, DailyBoxStatus DailyBox);

/// <summary>
/// The child's day across all of its active, running plans (B-606): the one place that says whether today's duty is
/// done, whether the day's rewards are unlocked, how long the streak is and whether the daily chest is earned. With a
/// single active plan it reads the same as that plan's <see cref="OverviewResponse"/>.
/// </summary>
/// <param name="ChildId">The child the day belongs to.</param>
/// <param name="Day">The server's calendar day (UTC).</param>
/// <param name="DutyDone">Every goal of every active plan is met - and there is at least one.</param>
/// <param name="GoalsTotal">Goals (daily and weekly) over all active plans.</param>
/// <param name="GoalsMet">Of those, the goals met.</param>
/// <param name="Outstanding">The child-facing lines of the open goals, plan by plan.</param>
/// <param name="RewardsUnlocked">Enough of the day's reward goals are met: the daily chest and the bonus training open. Reward
/// goals are the daily goals of all active plans, or every goal when no plan has a daily one; of daily goals three must be met
/// (all on a day with fewer) and at least one in every plan that has one, of weekly goals alone all (B-1562).</param>
/// <param name="CurrentStreak">Consecutive complete days up to today over all plans (the child's streak).</param>
/// <param name="Positions">The positions of all active plans, each carrying its plan and subject.</param>
/// <param name="DailyBox">Today's reward chest.</param>
/// <param name="RewardGoalsTotal">How many reward goals the day has - the list behind <paramref name="RewardsUnlocked"/>.</param>
/// <param name="RewardGoalsMet">Of those, the goals met; the chest's progress bar.</param>
/// <param name="RewardCadence"><c>Daily</c> when the reward goals are the daily goals, <c>Weekly</c> when there are only
/// weekly ones, <c>None</c> without any goal - what the child is told still stands before the chest.</param>
/// <param name="RewardGoalsNeeded">How many reward goals must be met to unlock the rewards, read from today's state (B-1562): the
/// threshold, or more while a plan with daily goals has none met yet (three met in one subject, the other untouched: four). The child is told
/// "still N goals" as this minus <paramref name="RewardGoalsMet"/>, so no client keeps its own copy of the threshold.</param>
/// <param name="DailyGoalsTotal">Of <paramref name="GoalsTotal"/>, the goals due today - daily ones and a remediation "until done"
/// (B-1636). The child's "goals today"; the father's daily overview carries the same figure.</param>
/// <param name="DailyGoalsMet">Of those, the goals met.</param>
/// <param name="WeeklyGoalsTotal">Of <paramref name="GoalsTotal"/>, the goals due this week; with the daily ones they make up the total.</param>
/// <param name="WeeklyGoalsMet">Of those, the goals met.</param>
/// <param name="LearnedSeconds">Today's learning time (B-781): per round the gaps between its start and its answers, each capped at a
/// minute, plus the child's finished tests. Time without an answer is not counted. Display only - no duty, penalty or coin hangs on it.
/// The supervisor's evaluation (<c>practicedSeconds</c>) rests on the same definition.</param>
/// <param name="LearnedCorrect">Today's right answers, as the evaluation counts them; with <paramref name="LearnedSeconds"/> the pace
/// "right answers per active minute".</param>
/// <param name="CoinsToday">The coins the child earned today (B-1032): the day's positive ledger entries of the earned coin kinds,
/// the same number as the father's daily overview (<c>ChildDay.CoinsToday</c>) - no gems, fines, purchases or gifts. The start page
/// and the round end show it as one sum instead of a row of small "+1".</param>
/// <param name="MadeGoodCoins">What the child got back today for yesterday's penalties (B-594, make-good): half of each, because it
/// met the whole duty of today. 0 when nothing was due. Not part of <paramref name="CoinsToday"/> - a credit against a penalty is no earned coin.</param>
public record TodayResponse(int ChildId, DateOnly Day, bool DutyDone, int GoalsTotal, int GoalsMet,
    IReadOnlyList<string> Outstanding, bool RewardsUnlocked, int CurrentStreak, IReadOnlyList<PositionStatus> Positions,
    DailyBoxStatus DailyBox, int RewardGoalsTotal, int RewardGoalsMet, GoalCadence RewardCadence, int RewardGoalsNeeded,
    int DailyGoalsTotal, int DailyGoalsMet, int WeeklyGoalsTotal, int WeeklyGoalsMet, int LearnedSeconds,
    int LearnedCorrect, int CoinsToday, int MadeGoodCoins);

/// <summary>
/// The child's learning queue (B-220): what is due today, later this week and already overdue, each group ordered by what
/// doing nothing costs. It only reads - the duties come from the same computation as <see cref="TodayResponse"/>, so both
/// name the same goals as met. A duty whose period has closed is not in it: it is booked and cannot be made up, so only
/// cards and objectives are ever overdue.
/// </summary>
/// <param name="ChildId">The child the queue belongs to.</param>
/// <param name="Day">The learning day the queue is computed for (German time, B-730) - the same as <see cref="TodayResponse.Day"/>.</param>
/// <param name="Today">Due today: daily duties, duties "until done", cards due today, missions ending today and one-off
/// missions, which have no end.</param>
/// <param name="ThisWeek">Due later this week: weekly duties until Sunday (one with late cards stays here, marked
/// <c>CardsOverdue</c>) and missions ending after today.</param>
/// <param name="Overdue">Cards due before today of a position without an open goal, and objectives past their due date.</param>
public record QueueResponse(int ChildId, DateOnly Day, IReadOnlyList<QueueEntry> Today, IReadOnlyList<QueueEntry> ThisWeek,
    IReadOnlyList<QueueEntry> Overdue);

/// <summary>
/// One entry of the child's queue (B-220). Within a group the entries are ordered by <paramref name="PenaltyCoins"/>, highest
/// first, then by subject; entries without a price come last.
/// </summary>
/// <param name="Kind">What the entry is - an open set, a client skips a kind it does not know: <c>duty</c> (an open goal of a
/// position, with its due cards), <c>cards</c> (the due cards of a position without an open goal - a free one or one whose
/// goal is met), <c>mission</c> (an open mission), <c>objective</c> (an overdue objective). A position is one entry at most
/// (B-1414).</param>
/// <param name="Title">The exercise, mission or objective title as the child knows it.</param>
/// <param name="SubjectName">The subject of the position's plan ("" for missions, objectives and a plan without subject).</param>
/// <param name="DueBy">The last day of the entry: today for a daily goal, the Sunday of the week for a weekly goal, the period's
/// end for a mission, the due date for an objective, today for cards (overdue ones included: they are due now).
/// <c>null</c> = no date: a duty "until done", a one-off mission.</param>
/// <param name="Duty">The position carries a duty that day (the rule of <see cref="TodayResponse"/>); false for a free
/// position's cards, a mission and an objective - none of them is charged.</param>
/// <param name="PenaltyCoins">Coins the duty costs if its period passes unmet; only a <c>duty</c> entry whose period owes its duty
/// carries one (see <c>PositionStatus.OwesDuty</c>), every other entry 0.</param>
/// <param name="Count">How much is left: the cards the learn round brings today for <c>duty</c> and <c>cards</c> (in
/// "overdue" too - the late ones are among them), the steps still missing for <c>mission</c>, otherwise 0.</param>
/// <param name="Cadence">The cadence of a <c>duty</c> entry's goal; <c>None</c> for every other kind.</param>
/// <param name="PositionId">The position of a <c>duty</c> or <c>cards</c> entry, which leads into its plan's path.</param>
/// <param name="PlanId">The plan of that position.</param>
/// <param name="MissionId">The mission of a <c>mission</c> entry.</param>
/// <param name="ObjectiveId">The objective of an <c>objective</c> entry.</param>
/// <param name="CardsOverdue">A <c>duty</c> entry whose position has cards due before today (B-1414): the duty keeps its group -
/// the goal comes first - and the child is told the cards are late. A <c>cards</c> entry says the same by standing under
/// "overdue"; false for every other entry.</param>
/// <param name="Reason">Why the entry stands there, in words the child reads; set for a <c>bonus</c> entry (B-1205), else <c>null</c>.</param>
/// <param name="ExerciseId">The exercise of a <c>prep</c> entry (B-2301): the warm-up the child plays at <c>warm-up/{exerciseId}</c>; else <c>null</c>.</param>
public record QueueEntry(string Kind, string Title, string SubjectName, DateOnly? DueBy, bool Duty, int PenaltyCoins, int Count,
    GoalCadence Cadence, int? PositionId = null, int? PlanId = null, int? MissionId = null, int? ObjectiveId = null,
    bool CardsOverdue = false, string? Reason = null, int? ExerciseId = null);

/// <summary>Day-by-day progress over the entire run (completed days, goals reached, points). An open plan (no end date, B-735) is read up to today, so <c>TotalDays</c> counts the days run so far and grows each day.</summary>
public record ProgressResponse(int PlanId, DateOnly StartDate, DateOnly? EndDate, int DaysComplete,
    int TotalDays, int TotalPoints, int CurrentStreak, IReadOnlyList<ProgressDay> Days);

/// <summary>
/// Learning progress of a child on an item (front/back from the store, canonically word → translation).
/// <paramref name="KnowledgePercent"/> is the word's knowledge grade (B-1158) next to <paramref name="MasteryPercent"/>: the
/// mastery is the Leitner box, the knowledge grade weighs how the word was known (typed beats picked beats self-assessed)
/// and falls after a long pause. It belongs to the store word, so every item of one word carries the same value.
/// </summary>
public record ItemProgressResponse(int ItemId, int ExerciseId, int VocabularyId, string Front, string Back,
    int Box, int MaxBox, int MasteryPercent, int SeenCount, int CorrectCount,
    DateOnly? IntroducedAt, DateTime? LastAnswerAt, bool? LastCorrect,
    [property: System.Text.Json.Serialization.JsonPropertyName("vocabulary")] string Vocabulary,
    int KnowledgePercent = 0);

/// <summary>
/// Aggregated word mastery status across all exercises that use this store word. <c>SourceLanguage</c>/<c>TargetLanguage</c>
/// are the store entry's language pair (B-584): the father's review groups a page of weak words by it, because one review
/// takes one pair. <c>KnowledgePercent</c> (B-1158) is the word's knowledge grade, see <see cref="ItemProgressResponse"/>.
/// </summary>
public record WordMasteryResponse(int VocabularyId, string Word, string Translation, int ItemCount,
    int AvgMasteryPercent, int MinBox, int SeenCount, int CorrectCount, int CorrectPercent,
    [property: System.Text.Json.Serialization.JsonPropertyName("vocabulary")] string Vocabulary,
    string SourceLanguage = "", string TargetLanguage = "", int KnowledgePercent = 0);

/// <summary>
/// How one answer moved the knowledge grade of its word (B-1158): <paramref name="From"/> is the grade just before the answer
/// (after a pause already lowered by the decay), <paramref name="To"/> the grade after it. Equal values mean the answer did not
/// count for the grade (a repeat within the session, a learn card already counted). Never sent where the answer itself is still
/// secret - the test shows it on its result screen, not per question.
/// </summary>
public record KnowledgeJump(int From, int To);

/// <summary>A logged answer event from the item history.</summary>
public record HistoryResponse(DateTime At, string Source, int StageValue, string? GivenAnswer,
    bool WasCorrect, int? PlanPositionId);

/// <summary>One day of the child's own curve (B-1206).</summary>
/// <param name="Day">An evaluated learning day.</param>
/// <param name="ConsolidatedWords">Right answers that moved a word into the top box that day, summed over the subjects.</param>
public record ProgressCurvePoint(DateOnly Day, int ConsolidatedWords);

/// <summary>
/// The child's own curve (B-1206): the evaluated days of the last four weeks, oldest first. Deliberately only day and count - no
/// error kinds, no wrong answers and nothing of another child (B-644 decision 13).
/// </summary>
/// <param name="Points">One point per evaluated day.</param>
public record ProgressCurveResponse(IReadOnlyList<ProgressCurvePoint> Points);
