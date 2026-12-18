namespace Pugling.Contracts.Student;

/// <summary>How hard a word was won (B-1157): by the mistakes on the way to its card - never by chance.</summary>
public enum CardRarity
{
    /// <summary>Up to one mistake on the way.</summary>
    Common,
    /// <summary>Two to four mistakes.</summary>
    Rare,
    /// <summary>Five or more mistakes - the word the child toiled over most.</summary>
    Epic,
}

/// <summary>
/// One collected card: the word as it was when it was won (a snapshot - it stays if the catalog word goes). <paramref name="Meaning"/> is
/// the translation, shown because the card exists only once the word is mastered - not a solution to a task (hence not named so).
/// </summary>
public record CollectedCardView(int Id, string Word, string Meaning, CardRarity Rarity, DateTime CollectedAt, int Mistakes, bool Shiny);

/// <summary>
/// A unit's page of the album: <paramref name="Collected"/> of <paramref name="Total"/> words (the unit's distinct words). A page
/// is <paramref name="Complete"/> when every word has its card and the unit has enough words to be a set; then
/// <paramref name="BonusCoins"/> is the one-off set bonus, claimable until <paramref name="BonusClaimed"/> (B-1157 stage c).
/// </summary>
public record AlbumUnit(int UnitId, string Label, int Collected, int Total, IReadOnlyList<CollectedCardView> Cards,
    bool Complete, int BonusCoins, bool BonusClaimed);

/// <summary>The set bonus just booked for a completed album page (B-1157 stage c).</summary>
public record CardSetBonusClaimed(int UnitId, int Coins);

/// <summary>
/// The child's card album (B-1157, stage 1): the units in which it holds at least one card, with their progress, and the totals.
/// A card is won when a word's knowledge grade first reaches the threshold and stays for good.
/// </summary>
public record CardAlbum(int Collected, IReadOnlyList<AlbumUnit> Units);
