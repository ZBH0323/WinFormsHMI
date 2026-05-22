// 本项目为独立开发，参考了 PLC-CommunTools、HslCommunication 等开源项目的架构思想

using System.Data.SQLite;
using WinFormsHMI.Core.Interfaces;
using WinFormsHMI.Core.Models;

namespace WinFormsHMI.DataAccess.Repositories;

public class UserRepository : IDataRepository<UserModel>
{
    private readonly SQLiteHelper _db;

    public UserRepository(SQLiteHelper db)
    {
        _db = db;
    }

    public async Task<UserModel?> GetByIdAsync(int id)
    {
        const string sql = "SELECT Id, Username, PasswordHash, Role, CreatedAt FROM Users WHERE Id = @id";
        using var reader = await _db.ExecuteReaderAsync(sql, new SQLiteParameter("@id", id));
        if (await reader.ReadAsync())
        {
            return MapUserFromReader(reader);
        }
        return null;
    }

    public async Task<UserModel?> GetByUsernameAsync(string username)
    {
        const string sql = "SELECT Id, Username, PasswordHash, Role, CreatedAt FROM Users WHERE Username = @username";
        using var reader = await _db.ExecuteReaderAsync(sql, new SQLiteParameter("@username", username));
        if (await reader.ReadAsync())
        {
            return MapUserFromReader(reader);
        }
        return null;
    }

    public async Task<List<UserModel>> GetAllAsync()
    {
        var users = new List<UserModel>();
        const string sql = "SELECT Id, Username, PasswordHash, Role, CreatedAt FROM Users ORDER BY Id";
        using var reader = await _db.ExecuteReaderAsync(sql);
        while (await reader.ReadAsync())
        {
            users.Add(MapUserFromReader(reader));
        }
        return users;
    }

    public async Task<int> InsertAsync(UserModel entity)
    {
        const string sql = @"
INSERT INTO Users (Username, PasswordHash, Role, CreatedAt)
VALUES (@username, @passwordHash, @role, @createdAt);
SELECT last_insert_rowid();";
        var result = await _db.ExecuteScalarAsync(sql,
            new SQLiteParameter("@username", entity.Username),
            new SQLiteParameter("@passwordHash", entity.PasswordHash),
            new SQLiteParameter("@role", entity.Role),
            new SQLiteParameter("@createdAt", entity.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss")));
        return Convert.ToInt32(result);
    }

    public async Task<int> UpdateAsync(UserModel entity)
    {
        const string sql = @"
UPDATE Users SET Username = @username, PasswordHash = @passwordHash, Role = @role
WHERE Id = @id";
        return await _db.ExecuteNonQueryAsync(sql,
            new SQLiteParameter("@username", entity.Username),
            new SQLiteParameter("@passwordHash", entity.PasswordHash),
            new SQLiteParameter("@role", entity.Role),
            new SQLiteParameter("@id", entity.Id));
    }

    public async Task<int> DeleteAsync(int id)
    {
        const string sql = "DELETE FROM Users WHERE Id = @id";
        return await _db.ExecuteNonQueryAsync(sql, new SQLiteParameter("@id", id));
    }

    private static UserModel MapUserFromReader(SQLiteDataReader reader)
    {
        return new UserModel
        {
            Id = reader.GetInt32(0),
            Username = reader.GetString(1),
            PasswordHash = reader.GetString(2),
            Role = reader.GetString(3),
            CreatedAt = DateTime.Parse(reader.GetString(4))
        };
    }
}
