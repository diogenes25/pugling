namespace Pugling.Contracts.Student;

// Contract of "Vokabel-Türme" (B-851): a native game that assigns vocabulary tokens to towers. The server picks the
// material, grades every assignment, counts the play time and pays the coins; tower and token ids are opaque, so the run
// payload never reveals which token belongs to which tower.

/// <summary>
/// The child's tower game: the plan positions whose vocabulary a run can be built from, today's play time against the
/// limit (<paramref name="LimitSeconds"/> 0 = the game is off), today's tower-game coins against their own cap and
/// what the child has collected in the game (<paramref name="Progress"/>).
/// </summary>
public record TowerGameOverview(IReadOnlyList<TowerGamePosition> Positions, int PlayedSecondsToday, int LimitSeconds,
    int CoinsToday, int DailyCoinCap, TowerGameProgress Progress);

/// <summary>
/// What the child collected in the tower game, all by the server's own count of correct assignments.
/// <paramref name="Trophies"/> is the lifetime total, a count that is never spent; <paramref name="TrophyPath"/> are
/// the steps that pay gems once. <paramref name="Streak"/> counts the days in a row with at least
/// <paramref name="StreakWords"/> correct assignments; today counts as soon as <paramref name="WordsToday"/> reaches
/// that mark, and a streak met yesterday stays open today. A missed day ends the streak and costs nothing else.
/// </summary>
public record TowerGameProgress(int Trophies, IReadOnlyList<TowerTrophyStep> TrophyPath, int Streak, int WordsToday,
    int StreakWords, TowerGameChestState Chest);

/// <summary>One step of the trophy path: reaching <paramref name="Trophies"/> pays <paramref name="Gems"/> once.</summary>
public record TowerTrophyStep(int Trophies, int Gems, bool Reached);

/// <summary>
/// Today's game chest: it fills with correct assignments (<paramref name="Words"/> of <paramref name="WordsNeeded"/>)
/// and can be opened once per day when full (<paramref name="Ready"/>). A day without a chest costs nothing.
/// </summary>
public record TowerGameChestState(int Words, int WordsNeeded, bool Ready, bool OpenedToday);

/// <summary>
/// The hero skins of the tower game: the child's gem balance and every skin with its price and whether the child owns
/// it. Which skin the hero wears is remembered by the app; the server keeps what was bought.
/// </summary>
public record TowerSkinState(int Gems, IReadOnlyList<TowerSkinOffer> Skins);

/// <summary>A hero skin: its id, its price in gems (0 = free for everyone) and whether the child owns it.</summary>
public record TowerSkinOffer(string Id, int Cost, bool Owned);

/// <summary>The opened game chest: the gems it paid and today's chest afterwards.</summary>
public record TowerGameChestOpened(int GemsAwarded, TowerGameChestState Chest);

/// <summary>
/// A vocabulary position of a playable plan. <paramref name="WordCount"/> is the number of words in the exercise; a run
/// needs at least five. <paramref name="LevelsRequired"/> is how many passed levels meet the position's duty in the current
/// period and <paramref name="LevelsPassed"/> how many the child already holds (B-852, B-4701); 0 required = levels do not
/// count for this position. <paramref name="Free"/> marks the free run (B-5216): no plan position (<paramref
/// name="PlanPositionId"/> is -1), the words are the child's own weakest ones; it is offered whenever enough words are known,
/// also when no plan is playable.
/// </summary>
public record TowerGamePosition(int PlanPositionId, string PlanTitle, string? SubjectName, string ExerciseTitle,
    int WordCount, int LevelsRequired = 0, int LevelsPassed = 0, bool Free = false);

/// <summary>
/// Starts a tower-game run from the vocabulary of one plan position; <c>-1</c> starts the free run from the child's own
/// weakest words (B-5216).
/// </summary>
public record StartTowerRunDto(int PlanPositionId);

/// <summary>
/// A tower-game run. The client shows <paramref name="TowerSlots"/> towers at a time in the order of <paramref
/// name="Towers"/> and refills a slot after a correct assignment; <paramref name="Goal"/> solved towers win the level
/// (and pay its coins), but the run goes on for as long as the castle stands. <paramref name="Tokens"/> hold the words
/// of all towers; they follow the order of the towers only roughly (shuffled within small groups), so the client can
/// drop words the towers on the field are likely to ask for without learning which token fits which tower. A token
/// whose tower is not on the field yet acts as a distractor. <paramref name="TokenGroup"/> is the size of those groups:
/// the tokens at positions <c>g*TokenGroup</c> to <c>(g+1)*TokenGroup-1</c> are exactly the words of the towers at the
/// same positions, in another order. The app sends a heartbeat about every 15 seconds while the level is in the
/// foreground.
/// </summary>
public record TowerRunResponse(int RunId, int PlanPositionId, int Goal, int TowerSlots, IReadOnlyList<TowerTarget> Towers,
    IReadOnlyList<TowerToken> Tokens, int TokenGroup);

/// <summary>
/// A tower: an opaque id and the meaning (German) it asks for. <paramref name="Value"/> is what the word is worth for
/// the tower in the game, by the child's learning state: 3 for a new or weak word, 2 for one on its way, 1 for a well
/// learned one - the game pays more for the words that need the practice.
/// </summary>
public record TowerTarget(string TowerId, string Prompt, int Value);

/// <summary>
/// A dropped vocabulary token: an opaque id and the foreign word it carries. <paramref name="SpeechLang"/> is the
/// language the game may read the word aloud in once it was assigned correctly (the code of the vocabulary store,
/// e.g. "en"); <c>null</c> when the word has none. It is the same for every token of a run, so it reveals no pairing.
/// </summary>
public record TowerToken(string TokenId, string Word, string? SpeechLang = null);

/// <summary>
/// Assigns a token to a tower; both ids come from the run <paramref name="RunId"/>. <paramref name="Slot"/> (B-1159) is
/// the place of the tower on the game's map (0-based, in the order of the map's tower spots): a correct word counts for that
/// tower's next upgrade. Without it (the castle, an older app) the word counts for no tower.
/// </summary>
public record AssignTowerTokenDto(int RunId, string TokenId, string TowerId, int? Slot = null);

/// <summary>
/// The graded assignment. <paramref name="Expected"/> is the word the tower asked for (revealed after the answer).
/// <paramref name="Knowledge"/> (B-1158) is how the answer moved the knowledge grade of the tower's word; the game may ignore it.
/// <paramref name="Tower"/> (B-1159) is the tower at the given place afterwards; <c>null</c> when the assignment named none.
/// </summary>
public record TowerAssignResult(bool Correct, string Expected, KnowledgeJump? Knowledge = null, TowerSlotState? Tower = null);

/// <summary>
/// A tower of a run by the server's count (B-1159). <paramref name="Level"/> starts at 1 and rises only with a passed
/// writing round; <paramref name="Words"/> are the words it received that no upgrade used up yet, and
/// <paramref name="UpgradeReady"/> says a round can start: enough words (<paramref name="WordsNeeded"/>) and no wait.
/// <paramref name="WaitsForNewWord"/> is set after a round of the tower until it receives a word that round did not ask
/// (B-1245): a new try needs something new learnt.
/// </summary>
public record TowerSlotState(int Slot, int Level, int Words, int WordsNeeded, bool UpgradeReady, bool WaitsForNewWord = false);

/// <summary>
/// The help for a word of a writing round (B-1159), chosen before the answer: <see cref="Free"/> writes from memory,
/// <see cref="LetterBoxes"/> shows one box per letter, <see cref="LetterScramble"/> gives the letters to put in order.
/// The easier the help, the fewer points a right answer brings.
/// </summary>
public enum TowerUpgradeEase
{
    /// <summary>Written from memory alone.</summary>
    Free,
    /// <summary>One box per letter to type.</summary>
    LetterBoxes,
    /// <summary>The letters of the word, shuffled, to put in order.</summary>
    LetterScramble,
}

/// <summary>
/// The word asked now: its place <paramref name="Order"/> in the round (sent back with the help and the answer, so a
/// repeated tap cannot land on the next word), the meaning (German) to write the learnt word for, and the help the child
/// chose. <paramref name="Pattern"/> is the letter-box mask (an underscore per letter to type, every other character
/// fixed) once a help is chosen, or the word boundaries of a scramble of several words; <paramref name="Letters"/> are the
/// shuffled letters of the scramble help. <paramref name="Scramblable"/> says whether the scramble help can be chosen
/// (one or more words of 2 to 12 letters without hyphen or apostrophe).
/// </summary>
public record TowerUpgradePrompt(int Order, string Prompt, TowerUpgradeEase Ease, string? Pattern, IReadOnlyList<string>? Letters,
    bool Scramblable);

/// <summary>
/// A writing round that upgrades a tower (B-1159, B-1245). <paramref name="Points"/> of <paramref name="PointsNeeded"/>
/// are collected over all words; <paramref name="WordsLeft"/> are still to come, <paramref name="Current"/> is the word
/// asked now (<c>null</c> once the round is over). <paramref name="Succeeded"/> is <c>null</c> while the round runs, set
/// after the last word: <c>true</c> with enough points (the tower rose one level and the <paramref name="WordsUsed"/>
/// words written from memory are used up; helped and missed ones stay), <c>false</c> without them or once the round was
/// left (the tower keeps every word). <paramref name="Tower"/> is the tower afterwards. <paramref name="PointsNeeded"/> is the
/// bar of the level the round started on (five per needed word, B-1622) - a passed round keeps it, it does not follow the
/// risen tower.
/// </summary>
public record TowerUpgradeState(int Slot, int Points, int PointsNeeded, int WordsLeft, TowerUpgradePrompt? Current,
    bool? Succeeded, TowerSlotState Tower, int WordsUsed = 0);

/// <summary>
/// Chooses the help for the word at <paramref name="Order"/> (the word asked now); only a stronger help than the current
/// one, and only before its answer. Once shown, a help binds: leaving the round then books the word as a miss.
/// </summary>
public record EaseTowerUpgradeDto(int Order, TowerUpgradeEase Ease);

/// <summary>The written answer for the word at <paramref name="Order"/> (the word asked now).</summary>
public record AnswerTowerUpgradeDto(int Order, string GivenAnswer);

/// <summary>
/// The graded answer of a writing round. <paramref name="Expected"/> is the word that was asked (revealed after the
/// answer), <paramref name="Copy"/> its core the child copies after a miss - without bracketed explanations ("(pl.)")
/// and slot words, which the game's keyboard cannot type and the word does not need. <paramref name="PointsAwarded"/>
/// is what the answer brought (0 for a miss), <paramref name="Knowledge"/> how it moved the word's knowledge grade,
/// <paramref name="State"/> the round afterwards.
/// </summary>
public record TowerUpgradeAnswerResult(bool Correct, string Expected, string Copy, int PointsAwarded, KnowledgeJump? Knowledge,
    TowerUpgradeState State);

/// <summary>
/// Play time after a heartbeat. <paramref name="TimeUp"/> is set once the daily limit plus the grace time for the running
/// level is used up: the run takes no more assignments and the app ends the level.
/// </summary>
public record TowerHeartbeatResult(int PlayedSecondsToday, int LimitSeconds, bool TimeUp);

/// <summary>
/// Ends a run. <paramref name="Wave"/> is the wave the app reached - the one thing of a run only the app knows. The
/// server accepts it only as far as the run's counted play time makes it plausible.
/// </summary>
public record EndTowerRunDto(int Wave);

/// <summary>
/// The ended level, by the server's own count. <paramref name="CoinsAwarded"/> is cut to what is left of today's cap;
/// ending a run twice returns the same result and pays nothing more. <paramref name="Wave"/> is the reported wave as
/// far as the server accepted it. <paramref name="TrophiesAwarded"/> are the run's trophies: the value of every word
/// solved in it plus one per cleared wave, but never more waves than solved words - waves without words pay nothing.
/// <paramref name="Trophies"/> is the child's total afterwards, <paramref name="GemsAwarded"/> what trophy-path steps
/// reached with this run paid. <paramref name="LevelsRequired"/>/<paramref name="LevelsPassed"/> are the position's duty in
/// levels after this run, as in <see cref="TowerGamePosition"/> (B-4701).
/// </summary>
public record TowerRunEndResult(bool Won, int Solved, int Goal, int CoinsAwarded, int CoinsToday, int DailyCoinCap,
    int Wave, int TrophiesAwarded, int Trophies, int GemsAwarded, int LevelsRequired = 0, int LevelsPassed = 0);
