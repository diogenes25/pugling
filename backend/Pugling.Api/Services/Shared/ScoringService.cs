using Microsoft.Extensions.Options;
using Pugling.Api.Models;

namespace Pugling.Api.Services.Shared;

/// <summary>
/// The single place that translates a Leitner review into points: base points
/// (box/novelty × time-slot factor) plus event bonuses (combo; later fast answer, duration).
/// Deliberately bundles what used to be scattered across <c>PointsService</c> and the controller, so
/// new bonus kinds dock in exactly one place and every ledger entry carries its <see cref="PointKind"/>.
/// <b>Completely stateless</b> – a pure function. Until E12 a <c>PuglingDbContext</c> hung here, solely for
/// the time-slot lookup; ever since the slots became configuration (<see cref="ScoringOptions"/>), the point
/// calculation needs neither a database nor a cancellation token. That makes it testable without a host.
/// </summary>
public class ScoringService(IOptions<ScoringOptions> options)
{
    /// <summary>A single point contribution of a review – maps 1:1 to a <see cref="ChildPointsEntry"/>.</summary>
    public record Contribution(PointKind Kind, int Amount, string Reason);

    /// <summary>
    /// Overall result of a scored review: the ledger entries (<paramref name="Contributions"/>),
    /// the combo reached and – as a convenient direct access for the frontend – base points and combo bonus.
    /// </summary>
    public record ReviewScore(IReadOnlyList<Contribution> Contributions, int Combo)
    {
        /// <summary>Base points (without bonuses) – for <c>ReviewOutcome.Awarded</c>.</summary>
        public int BasePoints => Contributions.Where(c => c.Kind == PointKind.Base).Sum(c => c.Amount);
        /// <summary>Combo bonus of this review – for <c>ReviewOutcome.ComboBonus</c>.</summary>
        public int ComboBonus => Contributions.Where(c => c.Kind == PointKind.Combo).Sum(c => c.Amount);
        /// <summary>Fast-answer bonus of this review.</summary>
        public int SpeedBonus => Contributions.Where(c => c.Kind == PointKind.Speed).Sum(c => c.Amount);
        /// <summary>Sum of all contributions (base + bonuses).</summary>
        public int Total => Contributions.Sum(c => c.Amount);
    }

    /// <summary>Lower bound for the fast-answer measurement: below this it counts as a double click/automation, not as "fast".</summary>
    private const double MinSpeedSeconds = 1.0;

    /// <summary>
    /// Procedure-neutral point settings for a review – comes from the <see cref="PlanPosition"/>
    /// (per exercise). <paramref name="Label"/> goes into the ledger entry text.
    /// <para>
    /// <paramref name="TimeSlots"/> are the position's <b>own</b> time slots ("homework counts double between
    /// 13:00 and 15:00"); they are considered together with the global ones from
    /// <see cref="ScoringOptions"/>, never instead of them.
    /// </para>
    /// </summary>
    /// <remarks>
    /// <paramref name="TimeSlots"/> deliberately has <b>no default value</b> - same reason the project forbids
    /// one on a helper's cancellation token: an omitted argument would silently drop the position's windows,
    /// and the compiler would not say a word.
    /// </remarks>
    public record ScoreConfig(string Label, int NewContentPoints, int ComboThreshold, int ComboBonusPoints,
        int SpeedThresholdSeconds, int SpeedBonusPoints, IReadOnlyList<ScoringTimeSlot>? TimeSlots);

    /// <summary>
    /// Scores a review and returns all due point contributions. Call BEFORE the box promotion
    /// (<paramref name="box"/> in the state before it). <paramref name="isNew"/>: the content has not paid its
    /// new-content points yet (B-535) – it counts the most. Wrong answer → no points. <paramref name="postBox"/> is the box AFTER
    /// the promotion, only for the ledger entry text. <paramref name="elapsedSeconds"/> is the
    /// server-side measured time since the last answer (null for the first card of a session).
    /// <paramref name="hinted"/> (B-223): the child requested this card's hint today - the base is halved, rounded down, and
    /// the speed bonus is dropped; the combo counts as usual. No default: a caller that forgets it would pay a hinted card
    /// in full, and the compiler would not say a word.
    /// </summary>
    public ReviewScore ScoreReview(ScoreConfig cfg, bool isNew, int box, int postBox,
        bool wasCorrect, int combo, bool hinted, DateTime nowLocal, double? elapsedSeconds = null)
    {
        var contributions = new List<Contribution>();
        if (!wasCorrect)
            return new ReviewScore(contributions, combo);

        var basePoints = BasePoints(cfg, isNew, box, nowLocal);
        // Decision 3: noticeable for the son, traceable for the father in the ledger, but never so harsh that giving up
        // beats asking for the hint.
        if (hinted) basePoints /= 2;
        var hintMark = hinted ? " (mit Tipp, ½)" : "";
        // A position without a card box (B-657) has no box to name.
        if (basePoints > 0)
            contributions.Add(new Contribution(PointKind.Base, basePoints, postBox > 0
                ? $"[{cfg.Label}] Leitner-Wiederholung richtig{hintMark} → Box {postBox}"
                : $"[{cfg.Label}] Richtig beantwortet{hintMark}"));

        var comboBonus = ComboBonus(cfg, combo);
        if (comboBonus > 0)
            contributions.Add(new Contribution(PointKind.Combo, comboBonus,
                // The hint mark here too: a base halved to 0 books no base row, and the father must still see the hint.
                $"[{cfg.Label}] Combo ×{combo} – Bonus!{hintMark}"));

        // A hinted answer is fast because of the hint; the bonus rewards knowing it, not reading it.
        if (!hinted && IsFastAnswer(cfg, elapsedSeconds))
            contributions.Add(new Contribution(PointKind.Speed, cfg.SpeedBonusPoints,
                $"[{cfg.Label}] Schnelle Antwort (≤ {cfg.SpeedThresholdSeconds}s) – Bonus!"));

        return new ReviewScore(contributions, combo);
    }

    /// <summary>
    /// Coins for a self-assessed "I knew it" on a rung of the ladder (B-657): the server checks nothing there, so the claim
    /// pays a token coin - something for every answer, but less than any checked hit. Once per word and day (the box).
    /// </summary>
    public const int ClaimCoins = 1;

    /// <summary>The token coin of a self-assessed "I knew it" (B-657) as a ledger contribution.</summary>
    public static Contribution ScoreClaim(ScoreConfig cfg) =>
        new(PointKind.Base, ClaimCoins, $"[{cfg.Label}] Selbst eingeschätzt: gewusst");

    /// <summary>
    /// The new-content points for a word written from memory on its learn card for the first time (B-657): the learn card
    /// is where a new word is learnt, so it pays what the first checked hit of a new word pays - weighted by the time slot,
    /// without combo or speed (the card is no drill).
    /// </summary>
    public Contribution ScoreNewWordRecall(ScoreConfig cfg, DateTime nowLocal) =>
        new(PointKind.Base, BasePoints(cfg, isNew: true, box: 0, nowLocal),
            $"[{cfg.Label}] Neues Wort aus dem Gedächtnis geschrieben");

    /// <summary>
    /// Fast enough for the bonus? Only if the feature is on (threshold &amp; bonus &gt; 0) and the measured
    /// time falls within the window [<see cref="MinSpeedSeconds"/>, threshold] – the lower bound prevents
    /// point farming through double submits.
    /// </summary>
    private static bool IsFastAnswer(ScoreConfig cfg, double? elapsedSeconds) =>
        cfg.SpeedThresholdSeconds > 0 && cfg.SpeedBonusPoints > 0
        && elapsedSeconds is { } s && s >= MinSpeedSeconds && s <= cfg.SpeedThresholdSeconds;

    /// <summary>
    /// Combo bonus per settings: every <see cref="ScoreConfig.ComboThreshold"/> hits in a row give
    /// an escalating bonus (base × milestone number). Threshold or base 0 → feature off.
    /// </summary>
    private static int ComboBonus(ScoreConfig cfg, int combo) =>
        cfg.ComboThreshold > 0 && cfg.ComboBonusPoints > 0 && combo > 0 && combo % cfg.ComboThreshold == 0
            ? cfg.ComboBonusPoints * (combo / cfg.ComboThreshold)
            : 0;

    /// <summary>
    /// Base points of a correct review, procedure-neutral: the first correct hit on new content
    /// (<paramref name="isNew"/>) counts the most, later ones less the higher the
    /// <paramref name="box"/>; weighted by the time slot active at that time of day.
    /// </summary>
    private int BasePoints(ScoreConfig cfg, bool isNew, int box, DateTime nowLocal)
    {
        int basePoints = isNew
            ? cfg.NewContentPoints                // new content (configurable)
            : Math.Max(2, 8 - box);               // repetition: the higher the box, the less

        return (int)Math.Round(basePoints * MultiplierAt(TimeOnly.FromDateTime(nowLocal), cfg.TimeSlots));
    }

    /// <summary>
    /// The multiplier for the time of day; 1.0 outside all slots or when the slots are switched off.
    /// <para>
    /// The position's own slots (<paramref name="positionSlots"/>) and the global ones form <b>one</b> list -
    /// they do not replace each other. A position slot therefore cannot silently drop the evening malus, and
    /// no factors get multiplied: predictability is the point of a server-authoritative score.
    /// </para>
    /// <para>
    /// Deterministically ordered: overlapping slots are allowed (the configuration does not forbid them), and
    /// without a fixed ordering the order in the file would decide which multiplier applies - the same correct
    /// answer would then yield a different number of points. The slot starting latest (the narrowest) wins, on
    /// a tie the one ending earlier - and on the same start <i>and</i> end the <b>global</b> one, because it
    /// enters the list first and the sort is stable. Which one wins there matters less than that it is fixed.
    /// </para>
    /// <para>
    /// The kill switch <c>Scoring:TimeSlotsEnabled=false</c> returns early and thus switches off the
    /// position's slots as well. That is not an oversight: otherwise the documentation checked in by
    /// <c>DocsCaptureTests</c> would again hang on the time of the run.
    /// </para>
    /// </summary>
    private double MultiplierAt(TimeOnly time, IReadOnlyList<ScoringTimeSlot>? positionSlots)
    {
        var global = options.Value;
        if (!global.TimeSlotsEnabled) return 1.0;

        return global.TimeSlots.Concat(positionSlots ?? [])
            .Where(s => s.Start <= time && time < s.End)
            .OrderByDescending(s => s.Start).ThenBy(s => s.End)
            .Select(s => s.Multiplier)
            .DefaultIfEmpty(1.0)
            .First();
    }
}
