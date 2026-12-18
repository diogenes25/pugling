namespace Pugling.Contracts;

/// <summary>Kinship role of a supervisor to the student (purely descriptive).</summary>
public enum SupervisorRelation
{
    /// <summary>Father. Here "father" really does mean father – the underlying domain line is an <c>Adult</c>.</summary>
    Father = 0,
    /// <summary>Mother.</summary>
    Mother = 1,
    /// <summary>Grandmother.</summary>
    Grandma = 2,
    /// <summary>Grandfather.</summary>
    Grandpa = 3,
    /// <summary>Legal guardian with no kinship (guardian, foster parents).</summary>
    Guardian = 4,
    /// <summary>Other supervising person – e.g. a teacher with a supervisory mandate.</summary>
    Other = 5,
}

/// <summary>Gender of the child (purely descriptive). Part of the exercise-independent profile; a later
/// study plan generator uses it at most for the language of address, never for filtering the material.</summary>
public enum Gender
{
    /// <summary>Not specified. Default – the UI then addresses the child in a gender-neutral way.</summary>
    None = 0,
    /// <summary>Male.</summary>
    Male = 1,
    /// <summary>Female.</summary>
    Female = 2,
    /// <summary>Diverse.</summary>
    Diverse = 3,
}

/// <summary>
/// Category of a points ledger entry – makes bonuses evaluable/cappable (e.g. "how many points
/// came from combo vs. time of day?"). <see cref="Base"/> is the default for legacy entries.
/// </summary>
public enum PointKind
{
    /// <summary>Base points for a correct repetition (incl. time-slot factor).</summary>
    Base = 0,
    /// <summary>Manual supervisor ledger entry (credit/redemption).</summary>
    Manual = 1,
    /// <summary>Combo bonus (hits in a row).</summary>
    Combo = 2,
    /// <summary>Bonus for a fast answer.</summary>
    Speed = 3,
    /// <summary>Reward for a completed mission (daily/weekly/extra goal).</summary>
    Mission = 4,
    /// <summary>Reward for an achieved award.</summary>
    Achievement = 5,
    /// <summary>Redemption of coins for a skin (negative entry).</summary>
    SkinPurchase = 6,
    /// <summary>Goal of a study plan position reached (daily/weekly goal of the exercise).</summary>
    Goal = 7,
    /// <summary>Redemption of coins for a family shop item (negative entry).</summary>
    ShopCoins = 8,
    /// <summary>Redemption of gems for a family shop item (negative entry).</summary>
    ShopGems = 9,
    /// <summary>Manual supervisor ledger entry in gems (gem counterpart to <see cref="Manual"/>; gift/correction).</summary>
    ManualGems = 10,
    /// <summary>Penalty because a mandatory goal of a study plan position was missed in the period (negative entry).</summary>
    GoalPenalty = 11,
    /// <summary>Reward for an achieved committed learning goal/objective or one of its milestones (coins).</summary>
    ObjectiveCoins = 12,
    /// <summary>Reward for an achieved stretch objective or one of its milestones (gems).</summary>
    ObjectiveGems = 13,
    /// <summary>
    /// Coins from the daily reward box: earned once per day with met daily goals, booked when the child opens the
    /// chest (B-527); see <see cref="DailyBoxGems"/>.
    /// </summary>
    DailyBoxCoins = 14,
    /// <summary>Gems from the daily reward box, booked when the child opens the chest (B-527), like <see cref="DailyBoxCoins"/>.</summary>
    DailyBoxGems = 15,
    /// <summary>
    /// Coins from the bonus training (extra exercises beyond the day's duty): paid per checked hit only, capped per day.
    /// </summary>
    ExtraTrainingCoins = 16,
    /// <summary>One-off bonus when the last task of a remediation position "daily, until done" is done (B-636).</summary>
    RemediationBonus = 17,
    /// <summary>Coins for a level won in the tower game "Vokabel-Türme" (B-851), capped per day on its own.</summary>
    TowerGameCoins = 18,
    /// <summary>
    /// Coins for a homework the supervisor accepted (B-760): booked once, when he accepts the child's hand-in. Its
    /// counterpart, the penalty for a homework handed in nothing by its due day, is a <see cref="GoalPenalty"/>.
    /// </summary>
    HomeworkCoins = 19,
    /// <summary>Gems for a step of the tower game's trophy path, booked once per step when a run's trophies reach it.</summary>
    TowerTrophyGems = 20,
    /// <summary>Gems from the tower game's own chest, which fills with correct assignments and opens once per day.</summary>
    TowerChestGems = 21,
    /// <summary>Redemption of gems for a streak shield (B-594, negative entry).</summary>
    StreakShieldPurchase = 22,
    /// <summary>Coins of a mini chest (B-779): replaces the base of every tenth right answer of a round, same expected value.</summary>
    MiniChest = 23,
    /// <summary>The extra gem of an epic mini chest (B-779).</summary>
    MiniChestGems = 24,
    /// <summary>Coins for a completed album page, claimed once per unit by the child (B-1157 stage c).</summary>
    CardSetCoins = 25,
}
