namespace Pugling.Contracts.Student;

// Contract of the child's self view (api/v1/student/me/…): balance, skins and the family shop from its
// perspective. The "My…" names deliberately separate the child's view from the identically named
// supervisor view - same thing, different cut (the child does not see the ChildId, for instance).

/// <summary>A single points ledger entry (credit positive, deduction negative) with category and its currency (derived from the kind, B-425).</summary>
public record MyPointsEntryResponse(int Id, int Amount, PointKind Kind, string Reason, DateTime CreatedAt, Currency Currency);

/// <summary>Account balance (wallet) of the child per currency. The ledger entries are under <c>points/entries</c>.</summary>
public record WalletResponse(int ChildId, int Coins, int Gems);

/// <summary>
/// The child's earned coins this week against its own previous week (B-253). <paramref name="WeekStart"/> is the
/// Monday of the running week (UTC); <paramref name="LastWeekSoFar"/> cuts the previous week at the same moment,
/// <paramref name="LastWeekTotal"/> is all of it. "Earned" = positive coin entries except the parent's gift - shop
/// purchases, fines and gems stay out.
/// </summary>
public record WeekCoinsResponse(DateOnly WeekStart, int ThisWeek, int LastWeekSoFar, int LastWeekTotal);

/// <summary>Skin state of the child: current gem balance, equipped and unlocked skins.</summary>
public record SkinStateResponse(int Gems, string Selected, IReadOnlyList<string> Owned);

/// <summary>
/// A purchasable offer from the family shop from the child's perspective (listing level). <c>CurrentStock</c> is the
/// child's <em>own</em> stock (B-645), and <c>Affordable</c> follows it. <c>NextRefillAtUtc</c> is when the stock is
/// refilled next, <c>null</c> when it never is.
/// </summary>
public record ShopListingResponse(int Id, int ShopArticleId, string ArticleNumber, string ArticleTitle,
    UnitType UnitType, ActionType ActionType, string Title, string Description,
    int CoinPrice, int GemPrice, int UnitsPerPurchase, int CurrentStock, bool Affordable,
    DateTime? NextRefillAtUtc);

/// <summary>
/// An entry in the child's aggregated inventory: article type → total quantity. <c>ShopArticleId</c> is
/// <c>null</c> if the article was deleted after purchase; title and unit then come from the
/// snapshot on the inventory. What was paid for remains visible – the child just can no longer redeem it,
/// because activation is addressed via the article id.
/// </summary>
public record MyInventoryItemResponse(int? ShopArticleId, string ArticleNumber, string Title,
    UnitType UnitType, ActionType ActionType, int Quantity);

/// <summary>The child's own purchase ledger entry in their cashbook.</summary>
public record MyShopPurchaseResponse(int Id, int? ShopListingId, string ArticleNumber, string Title,
    int CoinPrice, int GemPrice, int UnitsPerPurchase, ShopPurchaseStatus Status,
    DateTime PurchasedAt, DateTime? ClosedAt);

/// <summary>
/// The child's own activation request from their perspective. <c>RequestedBy</c> = <c>Supervisor</c> marks a redemption
/// the supervisor made on the child's behalf (B-665), so the child never meets an approval it did not ask for unexplained.
/// </summary>
public record MyActivationResponse(int Id, int? ShopArticleId, string ArticleTitle,
    UnitType UnitType, ActionType ActionType, int RequestedQuantity,
    ActivationRequestStatus Status, DateTime RequestedAt, DateTime? ClosedAt,
    ActivationRequester RequestedBy);

/// <summary>
/// The child's shop view: wallet, purchasable offers, aggregated inventory and purchase history.
/// <c>Purchases</c> is paged (<c>purchaseSkip</c>/<c>purchaseTake</c> query parameters on the endpoint,
/// total count in the <c>X-Total-Count</c> response header) - it no longer silently ends at a fixed
/// row count (B-99).
/// </summary>
public record ShopViewResponse(int Coins, int Gems,
    IReadOnlyList<ShopListingResponse> Available,
    IReadOnlyList<MyInventoryItemResponse> Inventory,
    IReadOnlyList<MyShopPurchaseResponse> Purchases);

/// <summary>Input for the activation request: how many units from the inventory should be redeemed.</summary>
public record ActivateDto(int Quantity);

/// <summary>
/// The child's streak shield (B-594): bought with gems, covers the first missed duty day of a running streak. <paramref name="Ready"/>
/// while one is waiting, <paramref name="CanBuy"/> when none waits, none was bought this week and the gems suffice.
/// </summary>
public record StreakShieldResponse(bool Ready, int Price, bool CanBuy, int Gems, DateOnly? LastCoveredDay);
