// 本项目为独立开发，参考了 PLC-CommunTools、HslCommunication 等开源项目的架构思想

using System.Data.SQLite;
using System.Text;
using WinFormsHMI.Core.Interfaces;
using WinFormsHMI.Core.Models;

namespace WinFormsHMI.DataAccess.Repositories;

public class AlarmRepository : IDataRepository<AlarmModel>
{
    private readonly SQLiteHelper _db;

    public AlarmRepository(SQLiteHelper db)
    {
        _db = db;
    }

    public async Task<AlarmModel?> GetByIdAsync(int id)
    {
        const string sql = @"
SELECT Id, AlarmCode, Level, Title, Message, DeviceName,
       IsAcknowledged, AcknowledgedBy, AcknowledgedAt, OccurredAt
FROM AlarmLogs WHERE Id = @id";
        using var reader = await _db.ExecuteReaderAsync(sql, new SQLiteParameter("@id", id));
        if (await reader.ReadAsync())
        {
            return MapAlarmFromReader(reader);
        }
        return null;
    }

    public async Task<List<AlarmModel>> GetAllAsync()
    {
        var alarms = new List<AlarmModel>();
        const string sql = @"
SELECT Id, AlarmCode, Level, Title, Message, DeviceName,
       IsAcknowledged, AcknowledgedBy, AcknowledgedAt, OccurredAt
FROM AlarmLogs ORDER BY OccurredAt DESC";
        using var reader = await _db.ExecuteReaderAsync(sql);
        while (await reader.ReadAsync())
        {
            alarms.Add(MapAlarmFromReader(reader));
        }
        return alarms;
    }

    public async Task<List<AlarmModel>> GetFilteredAsync(DateTime? from, DateTime? to, string? level, bool? isAcknowledged)
    {
        var alarms = new List<AlarmModel>();
        var sql = new StringBuilder(@"
SELECT Id, AlarmCode, Level, Title, Message, DeviceName,
       IsAcknowledged, AcknowledgedBy, AcknowledgedAt, OccurredAt
FROM AlarmLogs WHERE 1=1");
        var parameters = new List<SQLiteParameter>();

        if (from.HasValue)
        {
            sql.Append(" AND OccurredAt >= @from");
            parameters.Add(new SQLiteParameter("@from", from.Value.ToString("yyyy-MM-dd HH:mm:ss")));
        }
        if (to.HasValue)
        {
            sql.Append(" AND OccurredAt <= @to");
            parameters.Add(new SQLiteParameter("@to", to.Value.ToString("yyyy-MM-dd HH:mm:ss")));
        }
        if (!string.IsNullOrEmpty(level))
        {
            sql.Append(" AND Level = @level");
            parameters.Add(new SQLiteParameter("@level", level));
        }
        if (isAcknowledged.HasValue)
        {
            sql.Append(" AND IsAcknowledged = @isAcknowledged");
            parameters.Add(new SQLiteParameter("@isAcknowledged", isAcknowledged.Value ? 1 : 0));
        }

        sql.Append(" ORDER BY OccurredAt DESC");
        using var reader = await _db.ExecuteReaderAsync(sql.ToString(), parameters.ToArray());
        while (await reader.ReadAsync())
        {
            alarms.Add(MapAlarmFromReader(reader));
        }
        return alarms;
    }

    public async Task<int> InsertAsync(AlarmModel entity)
    {
        const string sql = @"
INSERT INTO AlarmLogs (AlarmCode, Level, Title, Message, DeviceName,
                       IsAcknowledged, AcknowledgedBy, AcknowledgedAt, OccurredAt)
VALUES (@alarmCode, @level, @title, @message, @deviceName,
        @isAcknowledged, @acknowledgedBy, @acknowledgedAt, @occurredAt);
SELECT last_insert_rowid();";
        var result = await _db.ExecuteScalarAsync(sql,
            new SQLiteParameter("@alarmCode", entity.AlarmCode),
            new SQLiteParameter("@level", entity.Level),
            new SQLiteParameter("@title", entity.Title),
            new SQLiteParameter("@message", entity.Message),
            new SQLiteParameter("@deviceName", entity.DeviceName),
            new SQLiteParameter("@isAcknowledged", entity.IsAcknowledged ? 1 : 0),
            new SQLiteParameter("@acknowledgedBy", (object?)entity.AcknowledgedBy ?? DBNull.Value),
            new SQLiteParameter("@acknowledgedAt", entity.AcknowledgedAt.HasValue ? entity.AcknowledgedAt.Value.ToString("yyyy-MM-dd HH:mm:ss") : DBNull.Value),
            new SQLiteParameter("@occurredAt", entity.OccurredAt.ToString("yyyy-MM-dd HH:mm:ss")));
        return Convert.ToInt32(result);
    }

    public async Task<int> UpdateAsync(AlarmModel entity)
    {
        const string sql = @"
UPDATE AlarmLogs SET AlarmCode = @alarmCode, Level = @level, Title = @title,
       Message = @message, DeviceName = @deviceName,
       IsAcknowledged = @isAcknowledged, AcknowledgedBy = @acknowledgedBy,
       AcknowledgedAt = @acknowledgedAt, OccurredAt = @occurredAt
WHERE Id = @id";
        return await _db.ExecuteNonQueryAsync(sql,
            new SQLiteParameter("@alarmCode", entity.AlarmCode),
            new SQLiteParameter("@level", entity.Level),
            new SQLiteParameter("@title", entity.Title),
            new SQLiteParameter("@message", entity.Message),
            new SQLiteParameter("@deviceName", entity.DeviceName),
            new SQLiteParameter("@isAcknowledged", entity.IsAcknowledged ? 1 : 0),
            new SQLiteParameter("@acknowledgedBy", (object?)entity.AcknowledgedBy ?? DBNull.Value),
            new SQLiteParameter("@acknowledgedAt", entity.AcknowledgedAt.HasValue ? entity.AcknowledgedAt.Value.ToString("yyyy-MM-dd HH:mm:ss") : DBNull.Value),
            new SQLiteParameter("@occurredAt", entity.OccurredAt.ToString("yyyy-MM-dd HH:mm:ss")),
            new SQLiteParameter("@id", entity.Id));
    }

    public async Task<int> DeleteAsync(int id)
    {
        const string sql = "DELETE FROM AlarmLogs WHERE Id = @id";
        return await _db.ExecuteNonQueryAsync(sql, new SQLiteParameter("@id", id));
    }

    public async Task<int> AcknowledgeAsync(int id, string username)
    {
        const string sql = @"
UPDATE AlarmLogs SET IsAcknowledged = 1, AcknowledgedBy = @username,
       AcknowledgedAt = @acknowledgedAt
WHERE Id = @id";
        return await _db.ExecuteNonQueryAsync(sql,
            new SQLiteParameter("@username", username),
            new SQLiteParameter("@acknowledgedAt", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")),
            new SQLiteParameter("@id", id));
    }

    private static AlarmModel MapAlarmFromReader(SQLiteDataReader reader)
    {
        return new AlarmModel
        {
            Id = reader.GetInt32(0),
            AlarmCode = reader.GetString(1),
            Level = reader.GetString(2),
            Title = reader.GetString(3),
            Message = reader.GetString(4),
            DeviceName = reader.GetString(5),
            IsAcknowledged = reader.GetInt32(6) == 1,
            AcknowledgedBy = reader.IsDBNull(7) ? null : reader.GetString(7),
            AcknowledgedAt = reader.IsDBNull(8) ? null : DateTime.Parse(reader.GetString(8)),
            OccurredAt = DateTime.Parse(reader.GetString(9))
        };
    }
}
