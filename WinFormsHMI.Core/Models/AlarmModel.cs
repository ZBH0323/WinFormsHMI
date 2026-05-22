// 本项目为独立开发，参考了 PLC-CommunTools、HslCommunication 等开源项目的架构思想

namespace WinFormsHMI.Core.Models;

public class AlarmModel
{
    public int Id { get; set; }
    public string AlarmCode { get; set; } = string.Empty;
    public string Level { get; set; } = "General"; // Emergency, Important, General
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string DeviceName { get; set; } = string.Empty;
    public bool IsAcknowledged { get; set; }
    public string? AcknowledgedBy { get; set; }
    public DateTime? AcknowledgedAt { get; set; }
    public DateTime OccurredAt { get; set; } = DateTime.Now;
}

public class AlarmTriggeredEventArgs : EventArgs
{
    public AlarmModel Alarm { get; set; } = null!;
}
