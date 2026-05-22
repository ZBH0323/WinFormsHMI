// 本项目为独立开发，参考了 PLC-CommunTools、HslCommunication 等开源项目的架构思想

namespace WinFormsHMI.Core.Models;

public class ProductionData
{
    public int Id { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.Now;
    public int ProductCount { get; set; }
    public int GoodCount { get; set; }
    public int BadCount { get; set; }
    public double ProductionRate { get; set; }
}

public class ProductionReport
{
    public DateTime ReportDate { get; set; }
    public int TotalProductCount { get; set; }
    public int TotalGoodCount { get; set; }
    public int TotalBadCount { get; set; }
    public double AverageRate => TotalProductCount > 0 ? (double)TotalGoodCount / TotalProductCount * 100 : 0;
    public List<ProductionData> HourlyData { get; set; } = new();
}

public class DataUpdatedEventArgs : EventArgs
{
    public string DataType { get; set; } = string.Empty;
    public object? Value { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.Now;
}
