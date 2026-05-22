// 本项目为独立开发，参考了 PLC-CommunTools、HslCommunication 等开源项目的架构思想

using System.Data.SQLite;
using System.Text;
using WinFormsHMI.Core.Interfaces;

namespace WinFormsHMI.DataAccess.Repositories;

public class LogRepository
{
    private readonly SQLiteHelper _db;

    public LogRepository(SQLiteHelper db)
    {
        _db = db;
    }

    public async Task InsertOperationLogAsync(string username, string action, string? details)
    {
        const string sql = @"
INSERT INTO OperationLogs (Username, Action, Details, CreatedAt)
VALUES (@username, @action, @details, @createdAt)";
        await _db.ExecuteNonQueryAsync(sql,
            new SQLiteParameter("@username", username),
            new SQLiteParameter("@action", action),
            new SQLiteParameter("@details", (object?)details ?? DBNull.Value),
            new SQLiteParameter("@createdAt", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")));
    }

    public async Task InsertSystemLogAsync(string level, string message, string? exception)
    {
        const string sql = @"
INSERT INTO SystemLogs (Level, Message, Exception, Timestamp)
VALUES (@level, @message, @exception, @timestamp)";
        await _db.ExecuteNonQueryAsync(sql,
            new SQLiteParameter("@level", level),
            new SQLiteParameter("@message", message),
            new SQLiteParameter("@exception", (object?)exception ?? DBNull.Value),
            new SQLiteParameter("@timestamp", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")));
    }

    public async Task<List<LogEntry>> QueryOperationLogsAsync(string? username, DateTime? from, DateTime? to)
    {
        var logs = new List<LogEntry>();
        var sql = new StringBuilder(@"
SELECT Id, Username, Action, Details, CreatedAt
FROM OperationLogs WHERE 1=1");
        var parameters = new List<SQLiteParameter>();

        if (!string.IsNullOrEmpty(username))
        {
            sql.Append(" AND Username = @username");
            parameters.Add(new SQLiteParameter("@username", username));
        }
        if (from.HasValue)
        {
            sql.Append(" AND CreatedAt >= @from");
            parameters.Add(new SQLiteParameter("@from", from.Value.ToString("yyyy-MM-dd HH:mm:ss")));
        }
        if (to.HasValue)
        {
            sql.Append(" AND CreatedAt <= @to");
            parameters.Add(new SQLiteParameter("@to", to.Value.ToString("yyyy-MM-dd HH:mm:ss")));
        }

        sql.Append(" ORDER BY CreatedAt DESC");
        using var reader = await _db.ExecuteReaderAsync(sql.ToString(), parameters.ToArray());
        while (await reader.ReadAsync())
        {
            logs.Add(new LogEntry
            {
                Id = reader.GetInt32(0),
                Username = reader.GetString(1),
                Action = reader.GetString(2),
                Details = reader.IsDBNull(3) ? null : reader.GetString(3),
                Level = "Info",
                Timestamp = DateTime.Parse(reader.GetString(4))
            });
        }
        return logs;
    }

    public async Task<List<LogEntry>> QuerySystemLogsAsync(string? level, DateTime? from, DateTime? to, string? keyword)
    {
        var logs = new List<LogEntry>();
        var sql = new StringBuilder(@"
SELECT Id, Level, Message, Exception, Timestamp
FROM SystemLogs WHERE 1=1");
        var parameters = new List<SQLiteParameter>();

        if (!string.IsNullOrEmpty(level))
        {
            sql.Append(" AND Level = @level");
            parameters.Add(new SQLiteParameter("@level", level));
        }
        if (from.HasValue)
        {
            sql.Append(" AND Timestamp >= @from");
            parameters.Add(new SQLiteParameter("@from", from.Value.ToString("yyyy-MM-dd HH:mm:ss")));
        }
        if (to.HasValue)
        {
            sql.Append(" AND Timestamp <= @to");
            parameters.Add(new SQLiteParameter("@to", to.Value.ToString("yyyy-MM-dd HH:mm:ss")));
        }
        if (!string.IsNullOrEmpty(keyword))
        {
            sql.Append(" AND Message LIKE @keyword");
            parameters.Add(new SQLiteParameter("@keyword", $"%{keyword}%"));
        }

        sql.Append(" ORDER BY Timestamp DESC");
        using var reader = await _db.ExecuteReaderAsync(sql.ToString(), parameters.ToArray());
        while (await reader.ReadAsync())
        {
            logs.Add(new LogEntry
            {
                Id = reader.GetInt32(0),
                Level = reader.GetString(1),
                Message = reader.GetString(2),
                Exception = reader.IsDBNull(3) ? null : reader.GetString(3),
                Timestamp = DateTime.Parse(reader.GetString(4))
            });
        }
        return logs;
    }
}
