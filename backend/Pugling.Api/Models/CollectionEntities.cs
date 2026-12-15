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
}
