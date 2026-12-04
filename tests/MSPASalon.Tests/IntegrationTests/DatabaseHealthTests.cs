using Microsoft.Data.Sqlite;
using MSPASalon.Infrastructure;
using MSPASalon.Infrastructure.Database;
using MSPASalon.Tests.Framework;

namespace MSPASalon.Tests.IntegrationTests;

/// <summary>M5a (K36): startup integrity check and recovery from the latest backup.</summary>
public sealed class DatabaseHealthTests
{
    private static int MaxSchema() => DatabaseInitializer.LoadMigrations().Max(m => m.Version);

    [Test("M5A-01", "quick_check: database sehat terdeteksi Ok")]
    public void HealthyIsOk()
    {
        using var db = new TestDatabase();
        Assert.Equal(DatabaseHealth.Status.Ok, DatabaseHealth.Check(db.Path).Status);
    }

    [Test("M5A-02", "quick_check: file belum ada terdeteksi Missing (bukan error)")]
    public void MissingIsMissing()
    {
        var path = Path.Combine(Path.GetTempPath(), "mspasalon-tests", Guid.NewGuid().ToString("N") + ".db");
        Assert.Equal(DatabaseHealth.Status.Missing, DatabaseHealth.Check(path).Status);
    }

    [Test("M5A-03", "quick_check: file rusak (bukan SQLite) terdeteksi Corrupt")]
    public void CorruptIsDetected()
    {
        using var db = new TestDatabase();
        Corrupt(db.Path);
        Assert.Equal(DatabaseHealth.Status.Corrupt, DatabaseHealth.Check(db.Path).Status);
    }

    [Test("M5A-04", "FindLatestBackup: memilih backup valid, melewati file .db yang bukan backup")]
    public void FindsValidBackupSkipsJunk()
    {
        using var db = new TestDatabase();
        var backupDir = Path.Combine(db.Directory, "backup");
        var good = db.App.Backup.Backup(backupDir, "uji");
        File.WriteAllText(Path.Combine(backupDir, "bukan-backup.db"), "ini bukan database SQLite");

        var found = DatabaseHealth.FindLatestBackup(backupDir, MaxSchema());
        Assert.NotNull(found);
        Assert.Equal(Path.GetFullPath(good), found!.Path);
        Assert.Equal(MaxSchema(), found.SchemaVersion);
    }

    [Test("M5A-05", "Recover: database rusak dipulihkan dari backup, file rusak disimpan, admin bisa login")]
    public void RecoverEndToEnd()
    {
        using var db = new TestDatabase();
        var backupDir = Path.Combine(db.Directory, "backup");
        db.App.Backup.Backup(backupDir, "sebelum-rusak");

        Corrupt(db.Path);
        Assert.Equal(DatabaseHealth.Status.Corrupt, DatabaseHealth.Check(db.Path).Status);

        var latest = DatabaseHealth.FindLatestBackup(backupDir, MaxSchema());
        Assert.NotNull(latest);
        var aside = DatabaseHealth.RecoverFromBackup(db.Path, latest!.Path);

        Assert.True(File.Exists(aside), "file rusak disimpan sebagai cadangan");
        Assert.Equal(DatabaseHealth.Status.Ok, DatabaseHealth.Check(db.Path).Status);

        // Database usable again: the restored backup still has the seeded admin user.
        var app = new AppServices(db.Path, db.Clock);
        Assert.NotNull(app.Auth.Login("admin", "admin"));
    }

    private static void Corrupt(string path)
    {
        SqliteConnection.ClearAllPools();
        foreach (var ext in new[] { "-wal", "-shm" })
            if (File.Exists(path + ext)) File.Delete(path + ext);
        File.WriteAllBytes(path, System.Text.Encoding.ASCII.GetBytes("ini jelas bukan file database SQLite yang valid"));
    }
}
