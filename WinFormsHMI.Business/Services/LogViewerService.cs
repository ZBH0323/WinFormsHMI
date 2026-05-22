// 本项目为独立开发，参考了 PLC-CommunTools、HslCommunication 等开源项目的架构思想

using WinFormsHMI.Core.Interfaces;
using WinFormsHMI.DataAccess.Repositories;

namespace WinFormsHMI.Business.Services;

public class LogViewerService : ILogViewerService
{
    private readonly LogRepository _logRepo;

    public LogViewerService(LogRepository logRepo)
    {
        _logRepo = logRepo;
    }

    public async Task<List<LogEntry>> QuerySystemLogsAsync(string? level = null, DateTime? from = null,
        DateTime? to = null, string? keyword = null)
    {
        return await _logRepo.QuerySystemLogsAsync(level, from, to, keyword);
    }

    public async Task<List<LogEntry>> QueryOperationLogsAsync(string? username = null,
        DateTime? from = null, DateTime? to = null)
    {
        return await _logRepo.QueryOperationLogsAsync(username, from, to);
    }
}
