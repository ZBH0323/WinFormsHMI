// 本项目为独立开发，参考了 PLC-CommunTools、HslCommunication 等开源项目的架构思想

using System.Data.SQLite;
using Microsoft.Extensions.Logging;

namespace WinFormsHMI.DataAccess;

public class DataRetentionService
{
    private readonly SQLiteHelper _db;
    private readonly int _retentionDays;
    private readonly ILogger<DataRetentionService> _logger;

    public DataRetentionService(SQLiteHelper db, int retentionDays, ILogger<DataRetentionService> logger)
    {
        _db = db;
        _retentionDays = retentionDays;
        _logger = logger;
    }

    public async Task CleanupAsync()
    {
        var cutoff = DateTime.Now.AddDays(-_retentionDays).ToString("yyyy-MM-dd HH:mm:ss");
        _logger.LogInformation("Running data retention cleanup. Cutoff date: {Cutoff}", cutoff);

        int deletedProduction = await _db.ExecuteNonQueryAsync(
            "DELETE FROM ProductionData WHERE Timestamp < @cutoff",
            new SQLiteParameter("@cutoff", cutoff));
        _logger.LogInformation("Deleted {Count} production data records.", deletedProduction);

        int deletedAlarms = await _db.ExecuteNonQueryAsync(
            "DELETE FROM AlarmLogs WHERE OccurredAt < @cutoff",
            new SQLiteParameter("@cutoff", cutoff));
        _logger.LogInformation("Deleted {Count} alarm log records.", deletedAlarms);

        int deletedSystemLogs = await _db.ExecuteNonQueryAsync(
            "DELETE FROM SystemLogs WHERE Timestamp < @cutoff",
            new SQLiteParameter("@cutoff", cutoff));
        _logger.LogInformation("Deleted {Count} system log records.", deletedSystemLogs);

        int deletedOperationLogs = await _db.ExecuteNonQueryAsync(
            "DELETE FROM OperationLogs WHERE CreatedAt < @cutoff",
            new SQLiteParameter("@cutoff", cutoff));
        _logger.LogInformation("Deleted {Count} operation log records.", deletedOperationLogs);

        // Reclaim disk space
        await _db.ExecuteNonQueryAsync("VACUUM");
        _logger.LogInformation("Database VACUUM completed.");
    }
}
