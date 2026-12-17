namespace Pugling.Contracts.Student;

// The penalty notice (B-1692): penalties are booked lazily at the child's next login, so missed days land at once. The
// start page reads student/me/penalty-notice and the child confirms with student/me/penalty-notice/seen.

/// <summary>One booked penalty as the child sees it: the (negative) amount and the ledger text naming duty and day.</summary>
public record PenaltyNoticeEntry(int Id, int Amount, string Reason, DateTime CreatedAt);

/// <summary>
/// The penalties booked since the child last confirmed the notice, oldest first. <c>Total</c> is their sum (negative or 0);
/// no entries means nothing to show. The confirmation sends back the newest id shown (<c>UpToEntryId</c>).
/// </summary>
public record PenaltyNoticeResponse(int Total, int? UpToEntryId, IReadOnlyList<PenaltyNoticeEntry> Entries);

/// <summary>
/// The newest penalty id the notice showed. Penalties booked after it stay in the notice, so a penalty that arrived while
/// the page was open is never confirmed unseen.
/// </summary>
public record MarkPenaltyNoticeSeenDto(int UpToEntryId);

/// <summary>
/// The verdict on the last learning day with a duty (B-5206): <c>AllMet</c> is true when every task in force was met. The
/// client applauds once per <c>Day</c> and remembers it; the server keeps no state.
/// </summary>
public record DayPraiseResponse(DateOnly Day, bool AllMet);
