// 本项目为独立开发，参考了 PLC-CommunTools、HslCommunication 等开源项目的架构思想

using WinFormsHMI.Core.Models;

namespace WinFormsHMI.Core.Interfaces;

public interface IAlarmService
{
    event EventHandler<AlarmTriggeredEventArgs> AlarmTriggered;
    Task InitializeAsync();
    Task AcknowledgeAlarmAsync(int alarmId, string username);
    Task<List<AlarmModel>> GetAlarmsAsync(DateTime? from = null, DateTime? to = null, string? level = null, bool? isAcknowledged = null);
    Task ExportAlarmsAsync(string filePath, DateTime? from = null, DateTime? to = null);
}
