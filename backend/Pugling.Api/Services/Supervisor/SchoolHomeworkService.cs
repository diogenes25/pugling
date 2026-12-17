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
    LearningDay learningDay, TimeProvider time, IOptions<WebUntisOptions> options, ILogger<SchoolHomeworkService> logger)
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
    /// subject matched to a Pugling subject by name (case ignored), with the supervisor's tick and the child's confirmation;
    /// "missed" when its due day is over and it is done neither in WebUntis nor by the tick.
    /// The outcome is noted on the access either way. After the school rejected the login, the stored credentials are not tried
    /// again until the access is saved anew: every retry with a known-wrong password counts toward the school's lockout of the
    /// (often the parents') login.
    /// </summary>
    public async Task<Outcome<IReadOnlyList<SchoolHomeworkResponse>>> FetchAsync(int childId, DateOnly? from, DateOnly? to,
        CancellationToken ct)
    {
        var today = learningDay.Today;
        var start = from ?? today.AddDays(-DefaultDaysBack);
        // Without "to" the period runs a month ahead of whichever is later, today or "from" - never ends before a given start.
        var end = to ?? (start > today ? start : today).AddDays(DefaultDaysAhead);
        if (end < start) return Fail<IReadOnlyList<SchoolHomeworkResponse>>(ApiErrors.ValidationError, "to must not be before from.");
        if (end.DayNumber - start.DayNumber >= MaxRangeDays)
            return Fail<IReadOnlyList<SchoolHomeworkResponse>>(ApiErrors.ValidationError, $"The period may span at most {MaxRangeDays} days.");

        var fetched = await WithSchoolLoginAsync(childId,
            (login, _, token) => connector.FetchHomeworkAsync(login, start, end, token), ct);
        if (fetched.Error is { } failed) return Fail<IReadOnlyList<SchoolHomeworkResponse>>(failed, fetched.Detail!);
        var (account, homework) = fetched.Value;

        var subjects = await SubjectIdsByNameAsync(ct);
        var mine = homework.Where(h => h.ElementIds.Contains(account.StudentId)).OrderBy(h => h.DueOn).ThenBy(h => h.Id).ToList();
        var ids = mine.Select(h => h.Id).ToList();
        var checks = await db.SchoolHomeworkChecks.AsNoTracking()
            .Where(c => c.ChildId == childId && ids.Contains(c.WebUntisId))
            .Select(c => new { c.WebUntisId, c.CheckedAt, CheckedBy = c.Adult != null ? c.Adult.Name : null })
            .ToDictionaryAsync(c => c.WebUntisId, ct);
        // The child's "yes, done" lives on the Pugling homework the import made; several entries of one subject share it.
        var confirmed = await db.SchoolHomeworkImports.AsNoTracking()
            .Where(i => i.ChildId == childId && ids.Contains(i.WebUntisId) && i.Homework != null
                && i.Homework.Status == HomeworkStatus.Done)
            .Select(i => new { i.WebUntisId, At = i.Homework!.Submissions.Min(s => (DateTime?)s.SubmittedAt) })
            .ToDictionaryAsync(i => i.WebUntisId, i => i.At, ct);

        var list = mine.Select(h =>
            {
                var check = checks.GetValueOrDefault(h.Id);
                var (subject, subjectId) = MatchSubject(h, subjects);
                return new SchoolHomeworkResponse(h.Id, subject, subjectId, h.Teacher, h.AssignedOn, h.DueOn, h.Text, h.Remark, h.Completed,
                    !h.Completed && check is null && h.DueOn < today,
                    check?.CheckedAt, check?.CheckedBy, confirmed.GetValueOrDefault(h.Id));
            })
            .ToList();
        return new(list);
    }

    /// <summary>
    /// Ticks a WebUntis homework of the child as done ("seen"), above the school's own flag. The id is not checked against
    /// WebUntis - that would cost a live login per tick, and a tick on an unknown id matches nothing in any list. A second
    /// tick keeps the first one.
    /// </summary>
    public async Task<SchoolHomeworkCheckResponse> CheckAsync(int childId, long webUntisId, int? adultId, CancellationToken ct)
    {
        if (await CheckOfAsync(childId, webUntisId, ct) is { } existing) return existing;
        db.SchoolHomeworkChecks.Add(new SchoolHomeworkCheck
        {
            ChildId = childId,
            WebUntisId = webUntisId,
            AdultId = adultId,
            CheckedAt = time.GetUtcNow().UtcDateTime,
        });
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // A parallel tick (two supervisors, a double click) won the unique key - its tick stands.
            db.ChangeTracker.Clear();
        }
        return (await CheckOfAsync(childId, webUntisId, ct))!;
    }

    /// <summary>Takes the supervisor's tick back; returns whether there was one.</summary>
    public async Task<bool> UncheckAsync(int childId, long webUntisId, CancellationToken ct) =>
        await db.SchoolHomeworkChecks.Where(c => c.ChildId == childId && c.WebUntisId == webUntisId).ExecuteDeleteAsync(ct) > 0;

    private Task<SchoolHomeworkCheckResponse?> CheckOfAsync(int childId, long webUntisId, CancellationToken ct) =>
        db.SchoolHomeworkChecks.AsNoTracking().Where(c => c.ChildId == childId && c.WebUntisId == webUntisId)
            .Select(c => new SchoolHomeworkCheckResponse(c.WebUntisId, c.CheckedAt, c.Adult != null ? c.Adult.Name : null))
            .FirstOrDefaultAsync(ct);

    /// <summary>
    /// Runs one fetch against the child's WebUntis with the stored login, behind every guard of the access: it exists, its host
    /// is still allowed, its login was not rejected before, its password is readable. A failed fetch maps to
    /// <c>school_login_failed</c> or <c>school_unreachable</c>; the outcome is noted on the access either way. Shared by the
    /// homework (B-654) and the timetable (B-1445), so both treat a wrong password the same way.
    /// </summary>
    public async Task<Outcome<(SchoolAccount Account, T Result)>> WithSchoolLoginAsync<T>(int childId,
        Func<WebUntisLogin, SchoolAccount, CancellationToken, Task<T>> fetch, CancellationToken ct)
    {
        var account = await db.SchoolAccounts.AsNoTracking().FirstOrDefaultAsync(a => a.ChildId == childId, ct);
        if (account is null)
            return Fail<(SchoolAccount, T)>(ApiErrors.SchoolAccountMissing,
                "The child has no school access. Set it up first (PUT school-account).");
        // The host rule is checked again here, not only on saving: a tightened rule must stop a stored access from sending the
        // password to a host it no longer allows.
        if (!IsAllowedServer(account.Server))
            return Fail<(SchoolAccount, T)>(ApiErrors.ValidationError,
                $"The stored server is not under {options.Value.AllowedHostSuffix}. Set the school access again.");
        if (account.LastFetchError == ApiErrors.SchoolLoginFailed.Code)
            return Fail<(SchoolAccount, T)>(ApiErrors.SchoolLoginFailed, LoginFailedDetail);

        string password;
        try
        {
            password = protector.Unprotect(account.ProtectedPassword);
        }
        catch (CryptographicException)
        {
            await NoteAsync(account, ApiErrors.SchoolSecretLost.Code, CancellationToken.None);
            return Fail<(SchoolAccount, T)>(ApiErrors.SchoolSecretLost,
                "The stored password can no longer be read. Set the password of the school access again.");
        }

        T result;
        try
        {
            result = await fetch(new WebUntisLogin(account.Server, account.School, account.UserName, password), account, ct);
        }
        catch (SchoolConnectorException ex)
        {
            // The cause stays in the log (its texts never carry the password); the API answers with the code only.
            logger.LogWarning(ex, "WebUntis fetch for child {ChildId} failed: {Failure}", childId, ex.Failure);
            var (error, detail) = ex.Failure switch
            {
                SchoolConnectorFailure.LoginFailed => (ApiErrors.SchoolLoginFailed, LoginFailedDetail),
                SchoolConnectorFailure.StudentIdRejected => (ApiErrors.SchoolStudentIdRejected,
                    "The school does not know the student id of this access. Check the student id in the school access; if it is right, the login may lack the right to see the timetable."),
                _ => (ApiErrors.SchoolUnreachable, "The school's WebUntis is not reachable right now. Try again later."),
            };
            await NoteAsync(account, error.Code, CancellationToken.None);
            return Fail<(SchoolAccount, T)>(error, detail);
        }

        await NoteAsync(account, null, CancellationToken.None);
        return new((account, result));
    }

    /// <summary>
    /// The subject a WebUntis homework belongs to (B-1444): its raw name first (a school writing "Englisch"), else the long
    /// names the school lists for that short name ("L" - "Latein"). Long names hitting different Pugling subjects give none -
    /// no subject is better than a wrong one. The name shown is the one long name where the school has exactly one, else
    /// the raw name; the import prefixes the text with it when no subject matched.
    /// </summary>
    private static (string Name, int? SubjectId) MatchSubject(WebUntisHomework homework, IReadOnlyDictionary<string, int> subjects)
    {
        var raw = homework.Subject.Trim();
        var longNames = homework.LongNames.Select(n => n.Trim()).Where(n => n.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var name = longNames.Count == 1 ? longNames[0] : raw;
        return (name, SubjectIdFor(raw, longNames, subjects));
    }

    /// <summary>
    /// The one rule that maps a WebUntis subject onto a Pugling subject, for homework and timetable alike (B-1541): the raw
    /// or short name first (decision 1 of B-1444 - a school writing "Englisch"), else the long names the school lists for
    /// it; long names hitting different Pugling subjects give none - no subject is better than a wrong one. Two rules would
    /// put the homework and the lesson of one hour on different subjects when the short and the long name hit two.
    /// </summary>
    public static int? SubjectIdFor(string raw, IEnumerable<string> longNames, IReadOnlyDictionary<string, int> subjects)
    {
        if (subjects.TryGetValue(raw.Trim(), out var byRaw)) return byRaw;
        var byLong = longNames.Select(n => subjects.TryGetValue(n.Trim(), out var id) ? id : (int?)null).OfType<int>().Distinct().ToList();
        return byLong.Count == 1 ? byLong[0] : null;
    }

    /// <summary>Pugling subjects by name, case ignored; of two subjects with one name the older wins, as on every read.</summary>
    public async Task<Dictionary<string, int>> SubjectIdsByNameAsync(CancellationToken ct) =>
        (await db.Subjects.AsNoTracking().OrderBy(s => s.Id).Select(s => new { s.Id, s.Name }).ToListAsync(ct))
            .GroupBy(s => s.Name.Trim(), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First().Id, StringComparer.OrdinalIgnoreCase);

    /// <summary>Whether the host is the allowed domain or below it - a bare host name, nothing else.</summary>
    private bool IsAllowedServer(string server)
    {
        var suffix = options.Value.AllowedHostSuffix.Trim().ToLowerInvariant();
        if (Uri.CheckHostName(server) != UriHostNameType.Dns) return false;
        return server == suffix || server.EndsWith("." + suffix, StringComparison.Ordinal);
    }

    private const string LoginFailedDetail =
        "The school rejected the login. Check user name, password and school, then save the school access again - until then the "
        + "stored login is not tried again.";

    /// <summary>
    /// Notes the fetch's outcome on the access - only if the access is still the one the fetch used. A change saved meanwhile
    /// (new password) must not inherit the old login's verdict, or the corrected access would stay locked.
    /// </summary>
    private async Task NoteAsync(SchoolAccount account, string? error, CancellationToken ct)
    {
        var now = time.GetUtcNow().UtcDateTime;
        var loadedAt = account.UpdatedAt;
        await db.SchoolAccounts.Where(a => a.ChildId == account.ChildId && a.UpdatedAt == loadedAt)
            .ExecuteUpdateAsync(a => a.SetProperty(x => x.LastFetchAt, now).SetProperty(x => x.LastFetchError, error), ct);
    }

    private static SchoolAccountResponse Map(SchoolAccount? a) => a is null
        ? new(false, null, null, null, null, null, null, null, null)
        : new(true, a.Server, a.School, a.UserName, a.StudentId, a.UpdatedAt, a.LastFetchAt, a.LastFetchError, a.LastImportOn);

    private static Outcome<SchoolAccountResponse> Invalid(string detail) => new(null, ApiErrors.ValidationError, detail);

    private static Outcome<T> Fail<T>(ApiError error, string detail) => new(default, error, detail);
}
