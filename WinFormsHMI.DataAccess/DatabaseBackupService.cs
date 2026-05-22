// 本项目为独立开发，参考了 PLC-CommunTools、HslCommunication 等开源项目的架构思想

using Microsoft.Extensions.Logging;

namespace WinFormsHMI.DataAccess;

public class DatabaseBackupService : IDisposable
{
    private readonly string _dbPath;
    private readonly string _backupDir;
    private readonly ILogger<DatabaseBackupService> _logger;
    private readonly CancellationTokenSource _cts;
    private readonly Task _backupLoopTask;

    public DatabaseBackupService(string dbPath, string backupTime, ILogger<DatabaseBackupService> logger)
    {
        _dbPath = dbPath;
        _logger = logger;
        _backupDir = Path.Combine(Path.GetDirectoryName(dbPath) ?? ".", "Backup");
        Directory.CreateDirectory(_backupDir);

        _cts = new CancellationTokenSource();

        // Calculate delay until the next scheduled backup time
        var now = DateTime.Now;
        var backup = TimeSpan.Parse(backupTime);
        var nextBackup = now.Date.Add(backup);
        if (nextBackup <= now)
            nextBackup = nextBackup.AddDays(1);

        var initialDelay = nextBackup - now;
        _logger.LogInformation("Backup scheduled at {NextBackup} (in {Delay})", nextBackup, initialDelay);

        _backupLoopTask = Task.Run(() => RunBackupLoopAsync(initialDelay, _cts.Token));
    }

    private async Task RunBackupLoopAsync(TimeSpan initialDelay, CancellationToken cancellationToken)
    {
        try
        {
            // Wait for the initial scheduled time
            await Task.Delay(initialDelay, cancellationToken);

            // Then backup every 24 hours
            using var timer = new PeriodicTimer(TimeSpan.FromHours(24));
            do
            {
                await DoBackupAsync();
            }
            while (await timer.WaitForNextTickAsync(cancellationToken));
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("Backup service stopped.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in backup loop.");
        }
    }

    private async Task DoBackupAsync()
    {
        try
        {
            if (!File.Exists(_dbPath))
            {
                _logger.LogWarning("Database file not found at {Path}, skipping backup.", _dbPath);
                return;
            }

            // Wait briefly to ensure no active write transactions
            await Task.Delay(1000);

            string backupFile = Path.Combine(_backupDir, $"backup_{DateTime.Now:yyyyMMdd_HHmmss}.db");

            // Use SQLite backup API for safe hot backup
            using var source = new System.Data.SQLite.SQLiteConnection(
                $"Data Source={_dbPath};Version=3;");
            source.Open();
            using var destination = new System.Data.SQLite.SQLiteConnection(
                $"Data Source={backupFile};Version=3;");
            destination.Open();

            source.BackupDatabase(destination, "main", "main", -1, null, 0);

            _logger.LogInformation("Database backup created: {File}", backupFile);

            // Cleanup: delete backups older than 30 days
            await Task.Run(() => CleanOldBackups());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Database backup failed.");
        }
    }

    private void CleanOldBackups()
    {
        try
        {
            var cutoff = DateTime.Now.AddDays(-30);
            foreach (var file in Directory.GetFiles(_backupDir, "backup_*.db"))
            {
                if (File.GetCreationTime(file) < cutoff)
                {
                    File.Delete(file);
                    _logger.LogInformation("Deleted old backup: {File}", file);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error cleaning old backups.");
        }
    }

    public void Dispose()
    {
        _cts.Cancel();
        _cts.Dispose();
    }
}
