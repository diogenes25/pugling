namespace Pugling.Contracts.Student;

// Contract of the mock exam over a class test's bundle (B-1750): a frozen random draw of checkable cards, asked strictly
// one after the other, graded only on submit. No coins, no duty, no learning state; the result is a percentage and a
// forecast grade by the grading key.

/// <summary>
/// A running mock exam round: how many cards it has, how many are answered, and the card to answer now (<c>null</c> once
/// every card is answered - the round then waits for its submit).
/// </summary>
public record ProbeRunResponse(int RunId, int ClassTestId, DateOnly Day, int Total, int Answered, ProbeCardView? Card);

/// <summary>
/// The card at the round's cursor, without its solution: the facets of <see cref="ExtraCard"/> at the card's checked
/// stage, never a hint (exam conditions). <c>CoinsPerHit</c> is always 0 - the mock exam pays nothing.
/// </summary>
public record ProbeCardView(int CardId, int Order, string ExerciseTitle, int Stage, ExtraCard Card);

/// <summary>The answer to the card at the cursor; <paramref name="CardId"/> must name that card.</summary>
public record ProbeAnswerDto(int CardId, string? GivenAnswer, IReadOnlyList<string>? GivenParts = null);

/// <summary>
/// The graded round. <paramref name="Total"/> counts the graded cards (a card whose exercise changed since the start is
/// left out), <paramref name="Percent"/> is the share of right ones, rounded to a whole number, and
/// <paramref name="ForecastGrade"/> the whole school grade 1 to 6 for it by the grading key. Both are null when no card
/// could be graded (every exercise of the round was edited since the start): such a round measured nothing.
/// <paramref name="CountsForDay"/> says whether this round is the day's forecast (the first round started that day
/// that was graded).
/// </summary>
public record ProbeResult(int RunId, int ClassTestId, DateOnly Day, int Total, int Correct, int? Percent, int? ForecastGrade,
    bool CountsForDay, IReadOnlyList<ProbeOutcome> Outcomes);

/// <summary>One graded card: the question, the expected answer (revealed after the submit) and what the child gave.</summary>
public record ProbeOutcome(int CardId, string ExerciseTitle, string? Prompt, string Expected, string? GivenAnswer,
    bool WasCorrect, int? GapIndex);

/// <summary>
/// The mock exams of a class test: the open round, if any, and per day the forecast - the first round started that day,
/// once submitted - oldest day first. A day whose first round is still open has no forecast yet.
/// </summary>
public record ProbeOverview(int ClassTestId, int? OpenRunId, IReadOnlyList<ProbeDayForecast> Days);

/// <summary>The forecast of one day: the first round of the day with its percentage and grade.</summary>
public record ProbeDayForecast(DateOnly Day, int RunId, int Total, int Correct, int Percent, int ForecastGrade);
