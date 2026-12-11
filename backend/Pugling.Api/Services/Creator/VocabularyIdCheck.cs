using Microsoft.EntityFrameworkCore;
using Pugling.Api.Data;
using Pugling.Api.Errors;

namespace Pugling.Api.Services.Creator;

/// <summary>
/// The one rule for store ids a creator sets explicitly, shared by the exercise controllers and the cloze store (B-1420).
/// A set id skips the store, so an unknown one would leave the entry unlinked and its <c>_self</c> link dangling (B-386,
/// B-387): <c>≤ 0</c> is malformed input (<c>validation_error</c>), an id without a store entry an unknown reference
/// (<c>invalid_reference</c>, B-329).
/// </summary>
public static class VocabularyIdCheck
{
    /// <summary>
    /// Returns the problem with the given ids, or <c>null</c> if every set id names a store entry. Unset ids are skipped.
    /// <paramref name="owner"/> names the entry in the message, e.g. "A translation pair's".
    /// </summary>
    public static async Task<RequestProblem?> ProblemAsync(PuglingDbContext db, IEnumerable<int?> ids, string owner, CancellationToken ct)
    {
        var set = ids.OfType<int>().ToList();
        if (set.Any(i => i <= 0))
            return RequestProblem.Invalid($"{owner} vocabularyId must be > 0 when set.");
        var distinct = set.Distinct().ToList();
        if (distinct.Count == 0) return null;
        var existing = await db.Vocabularies.Where(v => distinct.Contains(v.Id)).Select(v => v.Id).ToListAsync(ct);
        var missing = distinct.Except(existing).ToList();
        return missing.Count == 0 ? null : RequestProblem.UnknownReference($"Unknown vocabulary item IDs: {string.Join(", ", missing)}");
    }
}
