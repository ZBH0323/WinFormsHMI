// 本项目为独立开发，参考了 PLC-CommunTools、HslCommunication 等开源项目的架构思想

namespace WinFormsHMI.Core.Interfaces;

public interface ILogViewerService
{
    Task<List<LogEntry>> QuerySystemLogsAsync(string? level = null, DateTime? from = null, DateTime? to = null, string? keyword = null);
    Task<List<LogEntry>> QueryOperationLogsAsync(string? username = null, DateTime? from = null, DateTime? to = null);
}

public class LogEntry
{
    public int Id { get; set; }
    public string Level { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? Exception { get; set; }
    public string? Username { get; set; }
    public string? Action { get; set; }
    public string? Details { get; set; }
    public DateTime Timestamp { get; set; }
}
