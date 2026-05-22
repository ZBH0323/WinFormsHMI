// 本项目为独立开发，参考了 PLC-CommunTools、HslCommunication 等开源项目的架构思想

using Microsoft.Extensions.Logging;
using WinFormsHMI.Core.Interfaces;
using WinFormsHMI.Core.Models;
using WinFormsHMI.DataAccess.Repositories;

namespace WinFormsHMI.Business.Services;

public class ProductionService : IProductionService
{
    private readonly ProductionRepository _prodRepo;
    private readonly LogRepository _logRepo;
    private readonly ILogger<ProductionService> _logger;
    private int _productCount;
    private int _goodCount;
    private int _badCount;
    private readonly object _lock = new();

    public event EventHandler<DataUpdatedEventArgs>? ProductionUpdated;

    public ProductionService(ProductionRepository prodRepo, LogRepository logRepo, ILogger<ProductionService> logger)
    {
        _prodRepo = prodRepo;
        _logRepo = logRepo;
        _logger = logger;
    }

    public Task InitializeAsync()
    {
        // Reset daily counters
        lock (_lock)
        {
            _productCount = 0;
            _goodCount = 0;
            _badCount = 0;
        }
        _logger.LogInformation("ProductionService initialized");
        return Task.CompletedTask;
    }

    public async Task UpdateProductCountAsync(int count)
    {
        lock (_lock)
        {
            _productCount = count;
        }

        await SaveProductionDataAsync();
        await LogProductionEventAsync("UpdateProductCount", $"产品计数更新: {count}");

        ProductionUpdated?.Invoke(this, new DataUpdatedEventArgs
        {
            DataType = "ProductCount",
            Value = count,
            Timestamp = DateTime.Now
        });
    }

    public async Task UpdateQualityDataAsync(int goodCount, int badCount)
    {
        lock (_lock)
        {
            _goodCount = goodCount;
            _badCount = badCount;
        }

        await SaveProductionDataAsync();
        await LogProductionEventAsync("UpdateQualityData", $"质量数据更新 - 良品: {goodCount}, 次品: {badCount}");

        ProductionUpdated?.Invoke(this, new DataUpdatedEventArgs
        {
            DataType = "QualityData",
            Value = new { GoodCount = goodCount, BadCount = badCount },
            Timestamp = DateTime.Now
        });
    }

    private async Task SaveProductionDataAsync()
    {
        // Snapshot current values under lock
        int productCount, goodCount, badCount;
        lock (_lock)
        {
            productCount = _productCount;
            goodCount = _goodCount;
            badCount = _badCount;
        }

        var total = goodCount + badCount;
        double rate = total > 0 ? (double)goodCount / total * 100 : 0;

        var data = new ProductionData
        {
            Timestamp = DateTime.Now,
            ProductCount = productCount,
            GoodCount = goodCount,
            BadCount = badCount,
            ProductionRate = Math.Round(rate, 2)
        };

        await _prodRepo.InsertAsync(data);
    }

    private async Task LogProductionEventAsync(string action, string details)
    {
        try
        {
            var username = Core.Global.GlobalVariables.CurrentUsername ?? "system";
            await _logRepo.InsertOperationLogAsync(username, action, details);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to log production event: {Action}", action);
        }
    }

    public async Task<ProductionReport> GetDailyReportAsync(DateTime date)
    {
        _logger.LogInformation("Retrieving daily production report for {Date}", date.ToString("yyyy-MM-dd"));
        return await _prodRepo.GetDailyReportAsync(date);
    }

    public async Task<ProductionReport> GetMonthlyReportAsync(int year, int month)
    {
        _logger.LogInformation("Retrieving monthly production report for {Year}-{Month:D2}", year, month);
        return await _prodRepo.GetMonthlyReportAsync(year, month);
    }
}
