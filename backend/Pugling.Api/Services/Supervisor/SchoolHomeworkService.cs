using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Pugling.Api.Data;
using Pugling.Api.Errors;
using Pugling.Api.Models;

namespace Pugling.Api.Services.Supervisor;

/// <summary>
/// A child's school access and the homework read through it (B-654). The password is protected with Data Protection on the
/// way in and unprotected only for one fetch; nothing of the homework is stored - every read asks WebUntis live
/// (B-651 decision 4), only the time and result of the last fetch stay on the access.
/// </summary>
public class SchoolHomeworkService(PuglingDbContext db, IDataProtectionProvider protection, IWebUntisConnector connector,
    LearningDay learningDay, TimeProvider time, IOptions<WebUntisOptions> options)
{
    /// <summary>Upper bound of each text field of the access; WebUntis names and passwords are far shorter.</summary>
    public const int MaxFieldLength = 200;

    /// <summary>The longest period one fetch may span (days counted inclusively) - a school year, so a typo in a year cannot make the school list a decade.</summary>
    public const int MaxRangeDays = 366;

    /// <summary>The default period when the caller names none: a week back, a month ahead (B-655 assumption 2).</summary>
    public const int DefaultDaysBack = 7, DefaultDaysAhead = 30;

    private readonly IDataProtector protector = protection.CreateProtector("Pugling.SchoolAccount.v1");

    /// <summary>Result of a call: the value, or the error with its detail.</summary>
    public record Outcome<T>(T? Value, ApiError? Error = null, string? Detail = null);

    /// <summary>The child's access without its password; <c>Configured = false</c> when there is none.</summary>
    public async Task<SchoolAccountResponse> GetAsync(int childId, CancellationToken ct)
    {
        var account = await db.SchoolAccounts.AsNoTracking().FirstOrDefaultAsync(a => a.ChildId == childId, ct);
        return Map(account);
    }

    /// <summary>
    /// Sets up or changes the access. The password is required on setting up; on a change an empty one keeps the stored
    /// password, so the father need not type it again to fix the student id.
    /// </summary>
    public async Task<Outcome<SchoolAccountResponse>> SetAsync(int childId, SetSchoolAccountDto dto, CancellationToken ct)
    {
        var server = dto.Server?.Trim().ToLowerInvariant() ?? "";
        var school = dto.School?.Trim() ?? "";
        var userName = dto.UserName?.Trim() ?? "";
        if (server.Length == 0 || school.Length == 0 || userName.Length == 0)
            return Invalid("server, school and userName are required.");
        if (server.Length > MaxFieldLength || school.Length > MaxFieldLength || userName.Length > MaxFieldLength
            || dto.Password?.Length > MaxFieldLength)
            return Invalid($"No field may exceed {MaxFieldLength} characters.");
        if (!IsAllowedServer(server))
            return Invalid($"server must be a host name under {options.Value.AllowedHostSuffix} (e.g. nessa.{options.Value.AllowedHostSuffix}), without scheme or path.");
        if (dto.StudentId <= 0) return Invalid("studentId must be the child's WebUntis student id (a positive number).");

        var account = await db.SchoolAccounts.FirstOrDefaultAsync(a => a.ChildId == childId, ct);
        var hasPassword = !string.IsNullOrEmpty(dto.Password);
        if (account is null && !hasPassword) return Invalid("password is required when setting up the school access.");

        if (account is null)
        {
            account = new SchoolAccount { ChildId = childId };
            db.SchoolAccounts.Add(account);
        }
        account.Server = server;
        account.School = school;
        account.UserName = userName;
        account.StudentId = dto.StudentId;
        if (hasPassword) account.ProtectedPassword = protector.Protect(dto.Password!);
        account.UpdatedAt = time.GetUtcNow().UtcDateTime;
        // New credentials make the last fetch's verdict stale: a "login failed" must not stick to the corrected access.
        account.LastFetchAt = null;
        account.LastFetchError = null;
        await db.SaveChangesAsync(ct);
        return new(Map(account));
    }

    /// <summary>Removes the access; returns whether there was one.</summary>
    public async Task<bool> DeleteAsync(int childId, CancellationToken ct) =>
        await db.SchoolAccounts.Where(a => a.ChildId == childId).ExecuteDeleteAsync(ct) > 0;

    /// <summary>
    /// Fetches the child's homework of the period live from WebUntis: only homework recorded for the child's student id,
    /// subject matched to a Pugling subject by name (case ignored), "missed" when not completed and its due day is over.
    /// The outcome is noted on the access either way.
    /// </summary>
    public async Task<Outcome<IReadOnlyList<SchoolHomeworkResponse>>> FetchAsync(int childId, DateOnly? from, DateOnly? to,
        CancellationToken ct)
    {
        var today = learningDay.Today;
        var start = from ?? today.AddDays(-DefaultDaysBack);
        var end = to ?? today.AddDays(DefaultDaysAhead);
        if (end < start) return Fail<IReadOnlyList<SchoolHomeworkResponse>>(ApiErrors.ValidationError, "to must not be before from.");
        if (end.DayNumber - start.DayNumber >= MaxRangeDays)
            return Fail<IReadOnlyList<SchoolHomeworkResponse>>(ApiErrors.ValidationError, $"The period may span at most {MaxRangeDays} days.");

        var account = await db.SchoolAccounts.FirstOrDefaultAsync(a => a.ChildId == childId, ct);
        if (account is null)
            return Fail<IReadOnlyList<SchoolHomeworkResponse>>(ApiErrors.SchoolAccountMissing,
                "The child has no school access. Set it up first (PUT school-account).");

        string password;
        try
        {
            password = protector.Unprotect(account.ProtectedPassword);
        }
        catch (CryptographicException)
        {
            await NoteAsync(account, ApiErrors.SchoolSecretLost.Code, ct);
            return Fail<IReadOnlyList<SchoolHomeworkResponse>>(ApiErrors.SchoolSecretLost,
                "The stored password can no longer be read. Set the password of the school access again.");
        }

        IReadOnlyList<WebUntisHomework> fetched;
        try
        {
            fetched = await connector.FetchHomeworkAsync(new WebUntisLogin(account.Server, account.School, account.UserName, password),
                start, end, ct);
        }
        catch (SchoolConnectorException ex)
        {
            var (error, detail) = ex.Failure == SchoolConnectorFailure.LoginFailed
                ? (ApiErrors.SchoolLoginFailed, "The school rejected the login. Check user name, password and school of the school access.")
                : (ApiErrors.SchoolUnreachable, "The school's WebUntis is not reachable right now. Try again later.");
            await NoteAsync(account, error.Code, ct);
            return Fail<IReadOnlyList<SchoolHomeworkResponse>>(error, detail);
        }

        var subjects = (await db.Subjects.AsNoTracking().OrderBy(s => s.Id).Select(s => new { s.Id, s.Name }).ToListAsync(ct))
            .GroupBy(s => s.Name.Trim(), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First().Id, StringComparer.OrdinalIgnoreCase);

        var list = fetched
            .Where(h => h.ElementIds.Contains(account.StudentId))
            .OrderBy(h => h.DueOn).ThenBy(h => h.Id)
            .Select(h => new SchoolHomeworkResponse(h.Id, h.Subject, subjects.TryGetValue(h.Subject.Trim(), out var id) ? id : null,
                h.Teacher, h.AssignedOn, h.DueOn, h.Text, h.Remark, h.Completed, !h.Completed && h.DueOn < today))
            .ToList();

        await NoteAsync(account, null, ct);
        return new(list);
    }

    /// <summary>Whether the host is the allowed domain or below it - a bare host name, nothing else.</summary>
    private bool IsAllowedServer(string server)
    {
        var suffix = options.Value.AllowedHostSuffix.Trim().ToLowerInvariant();
        if (Uri.CheckHostName(server) != UriHostNameType.Dns) return false;
        return server == suffix || server.EndsWith("." + suffix, StringComparison.Ordinal);
    }

    private async Task NoteAsync(SchoolAccount account, string? error, CancellationToken ct)
    {
        account.LastFetchAt = time.GetUtcNow().UtcDateTime;
        account.LastFetchError = error;
        await db.SaveChangesAsync(ct);
    }

    private static SchoolAccountResponse Map(SchoolAccount? a) => a is null
        ? new(false, null, null, null, null, null, null, null)
        : new(true, a.Server, a.School, a.UserName, a.StudentId, a.UpdatedAt, a.LastFetchAt, a.LastFetchError);

    private static Outcome<SchoolAccountResponse> Invalid(string detail) => new(null, ApiErrors.ValidationError, detail);

    private static Outcome<T> Fail<T>(ApiError error, string detail) => new(default, error, detail);
}
