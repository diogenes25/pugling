using Microsoft.Data.Sqlite;

namespace Pugling.Api.Services.Shared;

/// <summary>
/// The folder of the homework photos (B-761): a child's exercise book, never public. It lives next to the database (or at
/// <c>HomeworkPhotos:Path</c>), outside the served media folder and outside the repository, so a backup of the database folder
/// carries it (decision 3) and no static-files middleware can ever reach it. One sub-folder per child, so deleting a child
/// can take all of its photos along without a database lookup.
/// </summary>
public class HomeworkPhotoStore(IConfiguration configuration, ILogger<HomeworkPhotoStore> logger)
{
    /// <summary>The folder name next to the database when no path is configured.</summary>
    public const string DefaultFolder = "pugling-homework-photos";

    /// <summary>The absolute root folder.</summary>
    public string Root { get; } = ResolvePath(configuration);

    /// <summary>
    /// <c>HomeworkPhotos:Path</c> when set, otherwise <see cref="DefaultFolder"/> beside the database file of
    /// <c>ConnectionStrings:Default</c> - the same rule as the key ring (<see cref="DataProtectionKeys"/>).
    /// </summary>
    public static string ResolvePath(IConfiguration configuration)
    {
        if (configuration["HomeworkPhotos:Path"] is { Length: > 0 } configured) return Path.GetFullPath(configured);
        var dataSource = new SqliteConnectionStringBuilder(configuration.GetConnectionString("Default") ?? "Data Source=pugling.db").DataSource;
        return Path.Combine(Path.GetDirectoryName(Path.GetFullPath(dataSource)) ?? ".", DefaultFolder);
    }

    /// <summary>Writes a photo of the child under a fresh, unguessable name and returns that name.</summary>
    public async Task<string> SaveAsync(int childId, byte[] content, string extension, CancellationToken ct)
    {
        var folder = ChildFolder(childId);
        Directory.CreateDirectory(folder);
        var fileName = $"{Guid.NewGuid():N}.{extension}";
        var full = Path.Combine(folder, fileName);
        try
        {
            await File.WriteAllBytesAsync(full, content, ct);
        }
        catch
        {
            // An aborted write leaves a half file that no row will ever name.
            File.Delete(full);
            throw;
        }
        return fileName;
    }

    /// <summary>The photo's bytes, or <c>null</c> when the file is gone.</summary>
    public async Task<byte[]?> ReadAsync(int childId, string fileName, CancellationToken ct)
    {
        var full = Resolve(childId, fileName);
        return File.Exists(full) ? await File.ReadAllBytesAsync(full, ct) : null;
    }

    /// <summary>
    /// Removes one photo and says whether it is gone - a missing file counts as gone. Never throws: it runs at the child's
    /// login, and a file a scanner or the backup holds open must not lock the child out; the caller retries on a later run.
    /// </summary>
    public bool Delete(int childId, string fileName)
    {
        string full;
        try
        {
            full = Resolve(childId, fileName);
        }
        catch (InvalidOperationException e)
        {
            // A corrupted name points at no file of this child - there is nothing to delete.
            logger.LogWarning(e, "Hausaufgaben-Foto von Kind {Child} hat einen ungültigen Dateinamen.", childId);
            return true;
        }
        try
        {
            File.Delete(full);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(e, "Hausaufgaben-Foto {File} von Kind {Child} ließ sich nicht löschen.", fileName, childId);
            return !Path.Exists(full);
        }
    }

    /// <summary>Removes all photos of a deleted child; a failure is logged, never thrown (the child is gone already).</summary>
    public void DeleteChild(int childId)
    {
        var folder = ChildFolder(childId);
        try
        {
            if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(e, "Foto-Ordner von Kind {Child} ließ sich nicht löschen.", childId);
        }
    }

    private string ChildFolder(int childId) => Path.Combine(Root, childId.ToString(System.Globalization.CultureInfo.InvariantCulture));

    // The file name comes from the database, never from a request; the check still keeps a corrupted row from reading outside
    // the child's folder.
    private string Resolve(int childId, string fileName)
    {
        if (fileName != Path.GetFileName(fileName) || fileName.Length == 0)
            throw new InvalidOperationException($"Ungültiger Dateiname '{fileName}'.");
        return Path.Combine(ChildFolder(childId), fileName);
    }
}
