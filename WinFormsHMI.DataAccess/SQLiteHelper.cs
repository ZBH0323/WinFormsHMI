// 本项目为独立开发，参考了 PLC-CommunTools、HslCommunication 等开源项目的架构思想

using System.Data;
using System.Data.SQLite;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Logging;

namespace WinFormsHMI.DataAccess;

public class SQLiteHelper : IDisposable
{
    private readonly string _connectionString;
    private readonly ILogger<SQLiteHelper> _logger;

    public SQLiteHelper(string dbPath, ILogger<SQLiteHelper> logger)
    {
        _connectionString = $"Data Source={dbPath};Version=3;Journal Mode=WAL;Foreign Keys=True;";
        _logger = logger;
        InitializeDatabase();
    }

    public SQLiteConnection GetConnection()
    {
        var conn = new SQLiteConnection(_connectionString);
        conn.Open();
        return conn;
    }

    public async Task<int> ExecuteNonQueryAsync(string sql, params SQLiteParameter[] parameters)
    {
        using var conn = GetConnection();
        using var cmd = new SQLiteCommand(sql, conn);
        if (parameters != null && parameters.Length > 0)
            cmd.Parameters.AddRange(parameters);
        return await cmd.ExecuteNonQueryAsync();
    }

    public async Task<object?> ExecuteScalarAsync(string sql, params SQLiteParameter[] parameters)
    {
        using var conn = GetConnection();
        using var cmd = new SQLiteCommand(sql, conn);
        if (parameters != null && parameters.Length > 0)
            cmd.Parameters.AddRange(parameters);
        return await cmd.ExecuteScalarAsync();
    }

    public async Task<SQLiteDataReader> ExecuteReaderAsync(string sql, params SQLiteParameter[] parameters)
    {
        var conn = GetConnection();
        // Connection will be closed when the reader is disposed (CommandBehavior.CloseConnection)
        using var cmd = new SQLiteCommand(sql, conn);
        if (parameters != null && parameters.Length > 0)
            cmd.Parameters.AddRange(parameters);
        return (SQLiteDataReader)await cmd.ExecuteReaderAsync(CommandBehavior.CloseConnection);
    }

    public async Task ExecuteTransactionAsync(Func<SQLiteConnection, SQLiteTransaction, Task> action)
    {
        using var conn = GetConnection();
        using var transaction = (SQLiteTransaction)conn.BeginTransaction();
        try
        {
            await action(conn, transaction);
            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public async Task BatchInsertAsync(string sql, List<SQLiteParameter[]> batchParams)
    {
        using var conn = GetConnection();
        using var transaction = (SQLiteTransaction)conn.BeginTransaction();
        try
        {
            using var cmd = new SQLiteCommand(sql, conn);
            foreach (var paramSet in batchParams)
            {
                cmd.Parameters.Clear();
                cmd.Parameters.AddRange(paramSet);
                await cmd.ExecuteNonQueryAsync();
            }
            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    private void InitializeDatabase()
    {
        string createTablesSql = @"
CREATE TABLE IF NOT EXISTS Users (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Username TEXT NOT NULL UNIQUE,
    PasswordHash TEXT NOT NULL,
    Role TEXT NOT NULL DEFAULT 'Guest',
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now','localtime'))
);

CREATE TABLE IF NOT EXISTS AlarmLogs (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    AlarmCode TEXT NOT NULL,
    Level TEXT NOT NULL DEFAULT 'General',
    Title TEXT NOT NULL,
    Message TEXT NOT NULL,
    DeviceName TEXT NOT NULL DEFAULT '',
    IsAcknowledged INTEGER NOT NULL DEFAULT 0,
    AcknowledgedBy TEXT,
    AcknowledgedAt TEXT,
    OccurredAt TEXT NOT NULL DEFAULT (datetime('now','localtime'))
);

CREATE TABLE IF NOT EXISTS ProductionData (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Timestamp TEXT NOT NULL DEFAULT (datetime('now','localtime')),
    ProductCount INTEGER NOT NULL DEFAULT 0,
    GoodCount INTEGER NOT NULL DEFAULT 0,
    BadCount INTEGER NOT NULL DEFAULT 0,
    ProductionRate REAL NOT NULL DEFAULT 0
);

CREATE TABLE IF NOT EXISTS OperationLogs (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Username TEXT NOT NULL,
    Action TEXT NOT NULL,
    Details TEXT,
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now','localtime'))
);

CREATE TABLE IF NOT EXISTS SystemLogs (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Level TEXT NOT NULL,
    Message TEXT NOT NULL,
    Exception TEXT,
    Timestamp TEXT NOT NULL DEFAULT (datetime('now','localtime'))
);

CREATE INDEX IF NOT EXISTS idx_alarmlogs_level ON AlarmLogs(Level);
CREATE INDEX IF NOT EXISTS idx_alarmlogs_occurred ON AlarmLogs(OccurredAt);
CREATE INDEX IF NOT EXISTS idx_production_timestamp ON ProductionData(Timestamp);
CREATE INDEX IF NOT EXISTS idx_operationlogs_created ON OperationLogs(CreatedAt);
CREATE INDEX IF NOT EXISTS idx_systemlogs_timestamp ON SystemLogs(Timestamp);
";
        using var conn = GetConnection();
        using var cmd = new SQLiteCommand(createTablesSql, conn);
        cmd.ExecuteNonQuery();

        // Create default admin user if not exists
        string checkAdminSql = "SELECT COUNT(*) FROM Users WHERE Username='admin'";
        using var checkCmd = new SQLiteCommand(checkAdminSql, conn);
        long count = (long)checkCmd.ExecuteScalar()!;
        if (count == 0)
        {
            // Generate PBKDF2 hash for admin user (password: admin123)
            byte[] salt = RandomNumberGenerator.GetBytes(16);
            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(
                Encoding.UTF8.GetBytes("admin123"), salt, 100000,
                HashAlgorithmName.SHA256, 32);
            string passwordHash = Convert.ToBase64String(salt) + "." + Convert.ToBase64String(hash);

            string insertSql = "INSERT INTO Users (Username, PasswordHash, Role) VALUES ('admin', @hash, 'Admin')";
            using var insertCmd = new SQLiteCommand(insertSql, conn);
            insertCmd.Parameters.AddWithValue("@hash", passwordHash);
            insertCmd.ExecuteNonQuery();
            _logger.LogInformation("Default admin user created. Username: admin, Password: admin123");

            // Create default operator user (password: operator123)
            salt = RandomNumberGenerator.GetBytes(16);
            hash = Rfc2898DeriveBytes.Pbkdf2(
                Encoding.UTF8.GetBytes("operator123"), salt, 100000,
                HashAlgorithmName.SHA256, 32);
            passwordHash = Convert.ToBase64String(salt) + "." + Convert.ToBase64String(hash);

            insertSql = "INSERT INTO Users (Username, PasswordHash, Role) VALUES ('operator', @hash, 'Operator')";
            using var insertCmd2 = new SQLiteCommand(insertSql, conn);
            insertCmd2.Parameters.AddWithValue("@hash", passwordHash);
            insertCmd2.ExecuteNonQuery();
            _logger.LogInformation("Default operator user created. Username: operator, Password: operator123");
        }
    }

    public void Dispose()
    {
        SQLiteConnection.ClearAllPools();
    }
}
