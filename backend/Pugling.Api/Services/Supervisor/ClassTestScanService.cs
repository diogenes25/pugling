using Microsoft.EntityFrameworkCore;
using Pugling.Api.Data;
using Pugling.Api.Errors;
using Pugling.Api.Models;

namespace Pugling.Api.Services.Supervisor;

/// <summary>
/// The scanned pages of a written class test (B-3202, B-684 decisions 1-3): the supervisor photographs the corrected test,
/// the files go to the child's folder of the photo store, and nothing here is reachable without the caller having checked
/// that the test belongs to one of the supervisor's children. The child never reads a scan.
/// </summary>
public class ClassTestScanService(PuglingDbContext db, TimeProvider time, HomeworkPhotoStore photoStore)
{
    /// <summary>At most this many pages per class test - a test is a handful of sheets, not a book.</summary>
    public const int MaxPagesPerTest = 10;

    /// <summary>Days after the upload when the file is deleted: long enough for repeating the test and the parents' talk.</summary>
    public const int RetentionDays = 90;

    /// <summary>Longest edge of the stored page - the same as a homework photo, handwriting stays readable.</summary>
    public const int LongestEdge = HomeworkService.PhotoLongestEdge;

    /// <summary>Result of an upload or a read: the value, or the error with its detail.</summary>
    public record Outcome<T>(T? Value, ApiError? Error = null, string? Detail = null);

    /// <summary>The pages of the test in upload order; expired files are deleted first.</summary>
    public async Task<IReadOnlyList<KlassenarbeitScanResponse>> ListAsync(Klassenarbeit test, CancellationToken ct)
    {
        await PurgeExpiredAsync(test.ChildId, ct);
        var rows = await db.KlassenarbeitScans.AsNoTracking().Where(s => s.KlassenarbeitId == test.Id).OrderBy(s => s.Id).ToListAsync(ct);
        return [.. rows.Select(Map)];
    }

    /// <summary>
    /// Adds the rendered pages. Files first, rows second: a row never names a file that was not written, and a failed save
    /// removes the files again. The child's stamp serializes uploads, so two parallel ones cannot both fill the last slots.
    /// </summary>
    public async Task<Outcome<IReadOnlyList<KlassenarbeitScanResponse>>> AddAsync(Klassenarbeit test,
        IReadOnlyList<RenderedVariant> pages, CancellationToken ct)
    {
        if (pages.Count == 0)
            return new(null, ApiErrors.ValidationError, "At least one page is needed.");
        // Read before the pages are counted: a parallel upload that commits in between makes this save fail.
        var child = await db.Children.FirstOrDefaultAsync(c => c.Id == test.ChildId, ct);
        if (child is null) return new(null, ApiErrors.NotFound, "Child not found.");
        var existing = await db.KlassenarbeitScans.CountAsync(s => s.KlassenarbeitId == test.Id && s.DeletedAt == null, ct);
        if (existing + pages.Count > MaxPagesPerTest)
            return new(null, ApiErrors.ClassTestScanLimit,
                $"At most {MaxPagesPerTest} pages per class test; {existing} are already stored.");

        var now = time.GetUtcNow().UtcDateTime;
        var added = new List<KlassenarbeitScan>(pages.Count);
        try
        {
            foreach (var page in pages)
                added.Add(new KlassenarbeitScan
                {
                    KlassenarbeitId = test.Id,
                    FileName = await photoStore.SaveAsync(test.ChildId, page.Content, page.Format, ct),
                    Width = page.Width,
                    Height = page.Height,
                    Bytes = page.Content.Length,
                    UploadedAt = now,
                });
            db.KlassenarbeitScans.AddRange(added);
            child.ConcurrencyStamp = Guid.NewGuid();
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            foreach (var written in added) photoStore.Delete(test.ChildId, written.FileName);
            db.ChangeTracker.Clear();
            return new(null, ApiErrors.ConcurrencyConflict, "Another upload arrived at the same time. Please try again.");
        }
        catch (DbUpdateException)
        {
            foreach (var written in added) photoStore.Delete(test.ChildId, written.FileName);
            db.ChangeTracker.Clear();
            // A parallel delete of the test (or the child) fails the insert on the foreign key: that is "gone", not a server fault.
            if (!await db.Klassenarbeiten.AnyAsync(k => k.Id == test.Id, ct)) return new(null, ApiErrors.NotFound, "Class test not found.");
            throw;
        }
        catch
        {
            foreach (var written in added) photoStore.Delete(test.ChildId, written.FileName);
            throw;
        }
        return new([.. added.Select(Map)]);
    }

    /// <summary>One page's bytes; a page past its retention period (or whose file is gone) answers 410.</summary>
    public async Task<Outcome<byte[]>> ReadAsync(Klassenarbeit test, int scanId, CancellationToken ct)
    {
        await PurgeExpiredAsync(test.ChildId, ct);
        var scan = await db.KlassenarbeitScans.AsNoTracking().FirstOrDefaultAsync(s => s.Id == scanId && s.KlassenarbeitId == test.Id, ct);
        if (scan is null) return new(null, ApiErrors.NotFound, "Page not found.");
        if (scan.DeletedAt is not null)
            return new(null, ApiErrors.ClassTestScanDeleted, $"The page was deleted {RetentionDays} days after the upload.");
        var content = await photoStore.ReadAsync(test.ChildId, scan.FileName, ct);
        return content is null ? new(null, ApiErrors.ClassTestScanDeleted, "The page file is missing.") : new(content);
    }

    /// <summary>Removes one page with its file; <c>false</c> when it is not a page of this test.</summary>
    public async Task<bool> DeleteAsync(Klassenarbeit test, int scanId, CancellationToken ct)
    {
        var scan = await db.KlassenarbeitScans.FirstOrDefaultAsync(s => s.Id == scanId && s.KlassenarbeitId == test.Id, ct);
        if (scan is null) return false;
        db.KlassenarbeitScans.Remove(scan);
        await db.SaveChangesAsync(ct);
        // After the commit: the row is gone, nothing may keep the file.
        photoStore.Delete(test.ChildId, scan.FileName);
        return true;
    }

    /// <summary>The file names of all pages still stored, for the caller that is about to delete the test.</summary>
    public Task<List<string>> FilesOfAsync(int testId, CancellationToken ct) =>
        db.KlassenarbeitScans.AsNoTracking().Where(s => s.KlassenarbeitId == testId && s.DeletedAt == null)
            .Select(s => s.FileName).ToListAsync(ct);

    /// <summary>Removes files whose test is gone (called after the commit of the test's delete).</summary>
    public void DeleteFiles(int childId, IEnumerable<string> files)
    {
        foreach (var file in files) photoStore.Delete(childId, file);
    }

    /// <summary>
    /// Deletes the files of the child's pages uploaded at least <see cref="RetentionDays"/> days ago and marks the rows. No
    /// timer: it runs where pages are read. The mark is set only where the file is gone, so a file held open is tried again.
    /// </summary>
    public async Task<int> PurgeExpiredAsync(int childId, CancellationToken ct)
    {
        var now = time.GetUtcNow().UtcDateTime;
        var cutoff = now.AddDays(-RetentionDays);
        var expired = await db.KlassenarbeitScans
            .Where(s => s.DeletedAt == null && s.Klassenarbeit!.ChildId == childId && s.UploadedAt <= cutoff)
            .ToListAsync(ct);
        var deleted = 0;
        foreach (var scan in expired.Where(s => photoStore.Delete(childId, s.FileName)))
        {
            scan.DeletedAt = now;
            deleted++;
        }
        if (deleted > 0) await db.SaveChangesAsync(ct);
        return deleted;
    }

    private static KlassenarbeitScanResponse Map(KlassenarbeitScan s) =>
        new(s.Id, s.UploadedAt, s.UploadedAt.AddDays(RetentionDays), s.Width, s.Height, s.DeletedAt);
}
