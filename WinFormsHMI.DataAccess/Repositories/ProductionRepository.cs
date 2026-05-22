// 本项目为独立开发，参考了 PLC-CommunTools、HslCommunication 等开源项目的架构思想

using System.Data.SQLite;
using WinFormsHMI.Core.Interfaces;
using WinFormsHMI.Core.Models;

namespace WinFormsHMI.DataAccess.Repositories;

public class ProductionRepository : IDataRepository<ProductionData>
{
    private readonly SQLiteHelper _db;

    public ProductionRepository(SQLiteHelper db)
    {
        _db = db;
    }

    public async Task<ProductionData?> GetByIdAsync(int id)
    {
        const string sql = @"
SELECT Id, Timestamp, ProductCount, GoodCount, BadCount, ProductionRate
FROM ProductionData WHERE Id = @id";
        using var reader = await _db.ExecuteReaderAsync(sql, new SQLiteParameter("@id", id));
        if (await reader.ReadAsync())
        {
            return MapProductionDataFromReader(reader);
        }
        return null;
    }

    public async Task<List<ProductionData>> GetAllAsync()
    {
        var data = new List<ProductionData>();
        const string sql = @"
SELECT Id, Timestamp, ProductCount, GoodCount, BadCount, ProductionRate
FROM ProductionData ORDER BY Timestamp DESC";
        using var reader = await _db.ExecuteReaderAsync(sql);
        while (await reader.ReadAsync())
        {
            data.Add(MapProductionDataFromReader(reader));
        }
        return data;
    }

    public async Task<List<ProductionData>> GetByDateRangeAsync(DateTime from, DateTime to)
    {
        var data = new List<ProductionData>();
        const string sql = @"
SELECT Id, Timestamp, ProductCount, GoodCount, BadCount, ProductionRate
FROM ProductionData
WHERE Timestamp >= @from AND Timestamp <= @to
ORDER BY Timestamp";
        using var reader = await _db.ExecuteReaderAsync(sql,
            new SQLiteParameter("@from", from.ToString("yyyy-MM-dd HH:mm:ss")),
            new SQLiteParameter("@to", to.ToString("yyyy-MM-dd HH:mm:ss")));
        while (await reader.ReadAsync())
        {
            data.Add(MapProductionDataFromReader(reader));
        }
        return data;
    }

    public async Task<ProductionReport> GetDailyReportAsync(DateTime date)
    {
        var report = new ProductionReport { ReportDate = date.Date };
        string dateStr = date.ToString("yyyy-MM-dd");

        const string sql = @"
SELECT Id, Timestamp, ProductCount, GoodCount, BadCount, ProductionRate
FROM ProductionData
WHERE Timestamp >= @from AND Timestamp < @to
ORDER BY Timestamp";
        var from = date.Date;
        var to = date.Date.AddDays(1);

        using var reader = await _db.ExecuteReaderAsync(sql,
            new SQLiteParameter("@from", from.ToString("yyyy-MM-dd HH:mm:ss")),
            new SQLiteParameter("@to", to.ToString("yyyy-MM-dd HH:mm:ss")));
        while (await reader.ReadAsync())
        {
            var pd = MapProductionDataFromReader(reader);
            report.HourlyData.Add(pd);
            report.TotalProductCount += pd.ProductCount;
            report.TotalGoodCount += pd.GoodCount;
            report.TotalBadCount += pd.BadCount;
        }
        return report;
    }

    public async Task<ProductionReport> GetMonthlyReportAsync(int year, int month)
    {
        var report = new ProductionReport { ReportDate = new DateTime(year, month, 1) };

        var from = new DateTime(year, month, 1);
        var to = from.AddMonths(1);

        const string sql = @"
SELECT Id, Timestamp, ProductCount, GoodCount, BadCount, ProductionRate
FROM ProductionData
WHERE Timestamp >= @from AND Timestamp < @to
ORDER BY Timestamp";

        using var reader = await _db.ExecuteReaderAsync(sql,
            new SQLiteParameter("@from", from.ToString("yyyy-MM-dd HH:mm:ss")),
            new SQLiteParameter("@to", to.ToString("yyyy-MM-dd HH:mm:ss")));
        while (await reader.ReadAsync())
        {
            var pd = MapProductionDataFromReader(reader);
            report.HourlyData.Add(pd);
            report.TotalProductCount += pd.ProductCount;
            report.TotalGoodCount += pd.GoodCount;
            report.TotalBadCount += pd.BadCount;
        }
        return report;
    }

    public async Task<int> InsertAsync(ProductionData entity)
    {
        const string sql = @"
INSERT INTO ProductionData (Timestamp, ProductCount, GoodCount, BadCount, ProductionRate)
VALUES (@timestamp, @productCount, @goodCount, @badCount, @productionRate);
SELECT last_insert_rowid();";
        var result = await _db.ExecuteScalarAsync(sql,
            new SQLiteParameter("@timestamp", entity.Timestamp.ToString("yyyy-MM-dd HH:mm:ss")),
            new SQLiteParameter("@productCount", entity.ProductCount),
            new SQLiteParameter("@goodCount", entity.GoodCount),
            new SQLiteParameter("@badCount", entity.BadCount),
            new SQLiteParameter("@productionRate", entity.ProductionRate));
        return Convert.ToInt32(result);
    }

    public async Task<int> UpdateAsync(ProductionData entity)
    {
        const string sql = @"
UPDATE ProductionData SET Timestamp = @timestamp, ProductCount = @productCount,
       GoodCount = @goodCount, BadCount = @badCount, ProductionRate = @productionRate
WHERE Id = @id";
        return await _db.ExecuteNonQueryAsync(sql,
            new SQLiteParameter("@timestamp", entity.Timestamp.ToString("yyyy-MM-dd HH:mm:ss")),
            new SQLiteParameter("@productCount", entity.ProductCount),
            new SQLiteParameter("@goodCount", entity.GoodCount),
            new SQLiteParameter("@badCount", entity.BadCount),
            new SQLiteParameter("@productionRate", entity.ProductionRate),
            new SQLiteParameter("@id", entity.Id));
    }

    public async Task<int> DeleteAsync(int id)
    {
        const string sql = "DELETE FROM ProductionData WHERE Id = @id";
        return await _db.ExecuteNonQueryAsync(sql, new SQLiteParameter("@id", id));
    }

    private static ProductionData MapProductionDataFromReader(SQLiteDataReader reader)
    {
        return new ProductionData
        {
            Id = reader.GetInt32(0),
            Timestamp = DateTime.Parse(reader.GetString(1)),
            ProductCount = reader.GetInt32(2),
            GoodCount = reader.GetInt32(3),
            BadCount = reader.GetInt32(4),
            ProductionRate = reader.GetDouble(5)
        };
    }
}
