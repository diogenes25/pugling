using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Pugling.Api.Data;

/// <summary>
/// The one test for "this save lost a race to a parallel request" (B-1601, B-1691). Two answers at once both find a
/// card's progress row missing and both add it; the unique index lets one through. The loser's caller clears the tracker
/// and works its request out again from the stored state, as if it had come right after the winner.
/// </summary>
public static class SaveRace
{
    /// <summary>
    /// Saves and returns <c>null</c> when it landed, or the caught error when it lost a race on a unique, primary or foreign
    /// key - then nothing of this save is in the database. Any other save error (NOT NULL, CHECK) propagates: retrying
    /// would only hide it. The caller keeps the returned error as the inner exception of a second loss.
    /// </summary>
    public static async Task<DbUpdateException?> TrySaveAsync(PuglingDbContext db, CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
            return null;
        }
        // SQLITE_CONSTRAINT_UNIQUE, _PRIMARYKEY and _FOREIGNKEY.
        catch (DbUpdateException e) when (e.InnerException is SqliteException { SqliteExtendedErrorCode: 2067 or 1555 or 787 })
        {
            return e;
        }
    }
}
