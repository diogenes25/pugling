namespace Pugling.Api.Models;

/// <summary>
/// A collected vocabulary card (B-1157): won once, when the word's knowledge grade first reaches
/// <see cref="CardService.GradeThreshold"/>, and kept for good even if the grade later decays. The word and its translation are
/// a snapshot, so the card outlives a removed catalog word (<see cref="VocabularyId"/> then becomes empty).
/// </summary>
public class CollectedCard
{
    public int Id { get; set; }
    public int ChildId { get; set; }
    public Child? Child { get; set; }
    public int? VocabularyId { get; set; }
    public Vocabulary? Vocabulary { get; set; }
    public string Word { get; set; } = "";
    public string Translation { get; set; } = "";
    public DateTime CollectedAt { get; set; }
    public CardRarity Rarity { get; set; }
    /// <summary>The wrong answers of the word before the card - what the rarity is read from.</summary>
    public int Mistakes { get; set; }
    /// <summary>
    /// The shiny variant (B-1157 stage c): fixed when the card is won (<see cref="CardService.IsShiny"/>), cosmetic only - it
    /// changes neither rarity nor coins. Cards won before the column existed stay plain.
    /// </summary>
    public bool IsShiny { get; set; }
}

/// <summary>
/// The one-off coin bonus for a completed album page (B-1157 stage c): one row per child and unit, written when the child claims
/// it. The row is what makes the bonus single - a unit that later grows new words does not pay a second time.
/// </summary>
public class CardSetBonus
{
    public int Id { get; set; }
    public int ChildId { get; set; }
    public Child? Child { get; set; }
    public int SeriesUnitId { get; set; }
    public SeriesUnit? SeriesUnit { get; set; }
    public int Coins { get; set; }
    public DateTime ClaimedAt { get; set; }
}
