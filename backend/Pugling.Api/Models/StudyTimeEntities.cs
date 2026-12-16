namespace Pugling.Api.Models;

/// <summary>
/// The penalty booked for a learning day under the child's minimum practice time (B-5212). At most one per child and day - the
/// unique index on (<see cref="ChildId"/>, <see cref="Day"/>) is what keeps two parallel logins from charging a day twice.
/// </summary>
public class StudyTimePenalty
{
    public int Id { get; set; }

    public int ChildId { get; set; }
    public Child? Child { get; set; }

    /// <summary>The learning day that fell short.</summary>
    public DateOnly Day { get; set; }

    /// <summary>Coins deducted (a positive value; the ledger entry is negative): the child's amount at settlement.</summary>
    public int Points { get; set; }

    /// <summary>Seconds of active practice the day held when it was settled; kept so the booking can be explained later.</summary>
    public int DoneSeconds { get; set; }

    public DateTime AppliedAt { get; set; }
}
