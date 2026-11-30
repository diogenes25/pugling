namespace Pugling.Contracts.Supervisor;

// Contract of the cutoff day (B-737): the one-time reset that switches a child's day planner from shadow to enforced.

/// <summary>
/// The supervisor's confirmation of the cutoff day. The reset cannot be undone through the API (only from the database backup), so
/// the request must name the child: a mistyped or missing name answers <c>400 validation_error</c> and changes nothing.
/// </summary>
/// <param name="Confirmation">The child's name, exactly as stored (surrounding spaces and letter case are ignored).</param>
public record PlannerCutoffDto(string? Confirmation);

/// <summary>
/// The result of the cutoff day: the planner now runs enforced, and these rows of the child were deleted in the same transaction.
/// Coins, gems, skins, shop purchases, the point ledger, class tests, the timetable and the reward history stay untouched.
/// </summary>
/// <param name="Mode">The planner mode after the cutoff: always <c>Enforced</c>.</param>
/// <param name="PlannerSince">The learning day the enforced planner counts from (the cutoff day).</param>
/// <param name="StudyPlans">Deleted study plans.</param>
/// <param name="PlanPositions">Deleted plan positions, with their per-position learning state, goal rewards and penalties.</param>
/// <param name="PracticeSessions">Deleted practice sessions.</param>
/// <param name="TestAttempts">Deleted test attempts.</param>
/// <param name="ItemProgress">Deleted per-word learning states across plans.</param>
/// <param name="ItemReviewEvents">Deleted per-word answer history.</param>
/// <param name="DailyPlans">Deleted daily plans (shadow plans included).</param>
/// <param name="DailyEvaluations">Deleted day evaluations: they were computed from the deleted answers.</param>
public record PlannerCutoffResponse(PlannerMode Mode, DateOnly PlannerSince, int StudyPlans, int PlanPositions, int PracticeSessions,
    int TestAttempts, int ItemProgress, int ItemReviewEvents, int DailyPlans, int DailyEvaluations);
