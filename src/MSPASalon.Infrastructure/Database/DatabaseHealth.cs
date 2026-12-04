using System.Text;
using Dapper;
using Microsoft.Data.Sqlite;

namespace MSPASalon.Infrastructure.Database;

/// <summary>
/// Startup integrity check and backup recovery (BUSINESS_RULES K36). Before the application opens the
/// database, <see cref="Check"/> runs <c>PRAGMA quick_check</c>; a damaged file is detected here so the UI
/// can offer a restore from the latest backup instead of failing with an opaque error mid-operation.
/// All members are static and UI-free, so they are testable without WPF.
/// </summary>
public static class DatabaseHealth
{
    public enum Status { Ok, Missing, Corrupt }

    public sealed record Result(Status Status, string Detail);

    /// <summary>A backup file that passed validation and may be used to recover.</summary>
    public sealed record BackupCandidate(string Path, int SchemaVersion, long SizeBytes, DateTime FileTime);

    // Tables a real POS Salon backup must contain (a subset is enough to reject unrelated .db files).
    private static readonly string[] RequiredTables = ["schema_version", "branch", "app_user", "role", "product"];

    /// <summary>
    /// Checks the live database file. A missing or empty file is <see cref="Status.Missing"/> (not an error:
    /// a fresh database will be created on first open). A file that cannot be opened as SQLite, or whose
    /// <c>quick_check</c> does not return "ok", is <see cref="Status.Corrupt"/>.
    /// </summary>
    public static Result Check(string databasePath)
    {
        var full = System.IO.Path.GetFullPath(databasePath);
        if (!File.Exists(full) || new FileInfo(full).Length == 0)
            return new Result(Status.Missing, "Database belum ada.");

        try
        {
            // Open with the same settings the app uses (WAL-aware), so the check matches real operation.
            using var c = new SqliteConnection(new SqliteConnectionStringBuilder
            {
                DataSource = full,
                Mode = SqliteOpenMode.ReadWrite,
                Cache = SqliteCacheMode.Private,
                Pooling = false,
            }.ToString());
            c.Open();
            var result = c.ExecuteScalar<string>("PRAGMA quick_check") ?? "(kosong)";
            return result == "ok" ? new Result(Status.Ok, "ok") : new Result(Status.Corrupt, result);
        }
        catch (SqliteException ex)
        {
            return new Result(Status.Corrupt, ex.Message);
        }
    }

    /// <summary>
    /// Newest valid POS Salon backup in <paramref name="backupDirectory"/>, or null if none. "Valid" means a
    /// readable SQLite file with the required tables, a passing integrity check, and a schema no newer than
    /// <paramref name="maxSchemaVersion"/> (so the running app can migrate it).
    /// </summary>
    public static BackupCandidate? FindLatestBackup(string backupDirectory, int maxSchemaVersion)
    {
        if (string.IsNullOrWhiteSpace(backupDirectory) || !Directory.Exists(backupDirectory)) return null;
        foreach (var file in Directory.EnumerateFiles(backupDirectory, "*.db")
                     .OrderByDescending(f => new FileInfo(f).LastWriteTimeUtc))
            if (TryValidate(file, maxSchemaVersion, out var candidate))
                return candidate;
        return null;
    }

    private static bool TryValidate(string path, int maxSchemaVersion, out BackupCandidate candidate)
    {
        candidate = null!;
        try
        {
            var header = new byte[16];
            using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                if (fs.Read(header, 0, 16) < 16 || Encoding.ASCII.GetString(header, 0, 15) != "SQLite format 3")
                    return false;

            using var c = new SqliteConnection(new SqliteConnectionStringBuilder
                { DataSource = path, Mode = SqliteOpenMode.ReadOnly, Pooling = false }.ToString());
            c.Open();
            var tables = c.Query<string>("SELECT name FROM sqlite_master WHERE type = 'table'")
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            if (!RequiredTables.All(tables.Contains)) return false;
            if ((c.ExecuteScalar<string>("PRAGMA integrity_check") ?? "") != "ok") return false;
            var version = c.ExecuteScalar<int?>("SELECT MAX(version) FROM schema_version") ?? 0;
            if (version > maxSchemaVersion) return false;

            candidate = new BackupCandidate(System.IO.Path.GetFullPath(path), version,
                new FileInfo(path).Length, File.GetLastWriteTime(path));
            return true;
        }
        catch (SqliteException) { return false; }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
    }

    /// <summary>
    /// Moves the damaged live database aside (kept for inspection, not deleted) and copies the backup into its
    /// place. Returns the path the damaged file was moved to. The caller then runs the normal initializer,
    /// which migrates the restored backup if it is older. Backups are self-contained (DELETE journal), so a
    /// plain file copy is clean; the copy is re-confirmed self-contained afterwards.
    /// </summary>
    public static string RecoverFromBackup(string databasePath, string backupPath)
    {
        var full = System.IO.Path.GetFullPath(databasePath);
        SqliteConnection.ClearAllPools();

        var aside = $"{full}.rusak-{DateTime.Now:yyyyMMdd_HHmmss}";
        for (var n = 2; File.Exists(aside); n++) aside = $"{full}.rusak-{DateTime.Now:yyyyMMdd_HHmmss}_{n}";
        if (File.Exists(full)) File.Move(full, aside);

        // The WAL side files belong to the file just moved aside; remove them so the restored copy starts clean.
        foreach (var ext in new[] { "-wal", "-shm" })
        {
            var side = full + ext;
            if (File.Exists(side)) { try { File.Delete(side); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
        }

        File.Copy(backupPath, full);
        using (var c = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = full, Pooling = false }.ToString()))
        {
            c.Open();
            DbConnectionFactory.MakeSelfContained(c);
        }
        return aside;
    }
}
