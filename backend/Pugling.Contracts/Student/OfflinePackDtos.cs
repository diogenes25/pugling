namespace Pugling.Contracts.Student;

// Contract of the offline pack (B-6101): the words of the child's playable vocabulary positions, handed to the device
// so it can play without the server and report its answers later (B-6102). The pack is the one place where the
// solutions of the game leave the server on purpose - see OfflinePackController.

/// <summary>
/// The offline pack of a child. <paramref name="PackId"/> is a sealed token (child, issue time, nonce) the device sends
/// back with its answers; the server reads it, the device must not. The pack is valid until <paramref name="ValidUntil"/>
/// (72 hours after <paramref name="IssuedAt"/>): answers given inside that window are accepted at sync time, at any later time.
/// </summary>
public record OfflinePackResponse(string PackId, DateTime IssuedAt, DateTime ValidUntil, int ValiditySeconds,
    IReadOnlyList<OfflinePackPosition> Positions);

/// <summary>A vocabulary position with its words. <paramref name="PlanPositionId"/> is the id the online game uses.</summary>
public record OfflinePackPosition(int PlanPositionId, string PlanTitle, string? SubjectName, string ExerciseTitle,
    IReadOnlyList<OfflinePackWord> Words);

/// <summary>
/// One word of a pack. <paramref name="WordRef"/> is a sealed reference bound to the child and the pack: the sync accepts
/// only references of the pack it names, so a device cannot report an answer for a word it was not given.
/// <paramref name="Foreign"/> is the learnt word (what a writing round asks for), <paramref name="Translation"/> its meaning
/// in German; <paramref name="Accepted"/> are the spellings the device may accept at once (the server grades again at
/// sync with the same rule as online). <paramref name="Value"/> is the tower value (3 new/weak, 2, 1) at issue time;
/// <paramref name="ArticleOptionalIn"/> is the language code in which a leading article may be dropped, or <c>null</c>.
/// </summary>
public record OfflinePackWord(string WordRef, string Foreign, string Translation, IReadOnlyList<string> Accepted, int Value,
    string? SpeechLang = null, string? ArticleOptionalIn = null);

/// <summary>
/// What a device reports after playing from a pack (B-6102): whole levels and written answers, each with an id the device
/// made up. Sending the same id again books nothing again. At most 50 levels, 500 assignments per level and 500 written answers.
/// </summary>
public record OfflineSyncRequest(string PackId, IReadOnlyList<OfflineLevelReport>? Levels = null,
    IReadOnlyList<OfflineWritingReport>? Writings = null);

/// <summary>
/// A level played offline. <paramref name="Wave"/> is the wave reached (counted only as far as the play time covers it);
/// the server decides by its own count of correct assignments whether the level was won and what it pays.
/// </summary>
public record OfflineLevelReport(string LevelId, int PlanPositionId, DateTime StartedAt, int Wave,
    IReadOnlyList<OfflineAssignReport> Assignments);

/// <summary>One assignment of a level: the pack references of the tower's word and of the dropped token's word.</summary>
public record OfflineAssignReport(DateTime At, string TowerWordRef, string TokenWordRef);

/// <summary>A written answer to the word <paramref name="WordRef"/>, with the help chosen before it.</summary>
public record OfflineWritingReport(string AnswerId, string WordRef, string? Given, DateTime At, TowerUpgradeEase Ease);

/// <summary>What the sync did with one report.</summary>
public enum OfflineSyncStatus
{
    /// <summary>Graded and booked.</summary>
    Applied,
    /// <summary>The id was reported before; nothing was booked again.</summary>
    Duplicate,
    /// <summary>Not accepted, see <see cref="OfflineSyncItemResult.Reason"/>; nothing of it was booked.</summary>
    Rejected,
}

/// <summary>
/// The outcome for one report. <paramref name="Reason"/> is a stable code for a rejection: <c>validation_error</c>,
/// <c>no_answers</c>, <c>outside_pack_window</c>, <c>unknown_position</c>, <c>position_not_playable</c> (plan inactive or not running on the
/// day played), <c>too_few_words</c>, <c>unknown_word</c>, <c>time_limit_reached</c> (the day's minutes, grace included, are used up) or the
/// code of a collided payout such as <c>concurrency_conflict</c> - the device sends that one again. A level id and a written-answer id share
/// one namespace per child: the same id for both kinds answers the second as <c>Duplicate</c>.
/// <paramref name="Level"/> is the end result of an applied level, <paramref name="Correct"/> the grade of an applied written answer.
/// </summary>
public record OfflineSyncItemResult(string ClientId, OfflineSyncStatus Status, string? Reason = null,
    TowerRunEndResult? Level = null, bool? Correct = null);

/// <summary>The outcome of a sync, one entry per reported level and written answer, in the order sent.</summary>
public record OfflineSyncResponse(IReadOnlyList<OfflineSyncItemResult> Results);
