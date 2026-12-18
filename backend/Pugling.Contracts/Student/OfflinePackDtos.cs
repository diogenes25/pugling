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
