// 本项目为独立开发，参考了 PLC-CommunTools、HslCommunication 等开源项目的架构思想

using WinFormsHMI.Core.Models;

namespace WinFormsHMI.Core.Interfaces;

public interface IProductionService
{
    event EventHandler<DataUpdatedEventArgs> ProductionUpdated;
    Task InitializeAsync();
    Task UpdateProductCountAsync(int count);
    Task UpdateQualityDataAsync(int goodCount, int badCount);
    Task<ProductionReport> GetDailyReportAsync(DateTime date);
    Task<ProductionReport> GetMonthlyReportAsync(int year, int month);
}
