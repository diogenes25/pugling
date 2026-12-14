using Microsoft.EntityFrameworkCore;
using Pugling.Api.Data;

namespace Pugling.Api.Tests;

/// <summary>
/// Writes an adult row into a database migrated only up to an older step. Today's <c>Adult</c> entity carries every column
/// added since (e.g. <c>PushDigest</c>), so adding it through EF fails on such a database; the raw insert names only the
/// columns the <c>Adults</c> table had at the base of the chain.
/// </summary>
internal static class LegacyAdultRow
{
    /// <summary>Inserts an adult with default values and returns its id.</summary>
    public static async Task<int> InsertAsync(PuglingDbContext db, string name)
    {
        await db.Database.ExecuteSqlAsync($"""
            INSERT INTO Adults (Name, IsAdmin, CreatedAt)
            VALUES ({name}, 0, '2026-11-01 08:00:00')
            """);
        return await db.Database.SqlQuery<int>($"SELECT MAX(Id) AS Value FROM Adults").SingleAsync();
    }
}
