// 本项目为独立开发，参考了 PLC-CommunTools、HslCommunication 等开源项目的架构思想

namespace WinFormsHMI.Core.Models;

public class CommunicationConfig
{
    public string Driver { get; set; } = "Simulated";
    public ModbusTcpConfig? ModbusTcp { get; set; }
    public SiemensS7Config? SiemensS7 { get; set; }
    public MitsubishiFxConfig? MitsubishiFx { get; set; }
}

public class ModbusTcpConfig
{
    public string Ip { get; set; } = "127.0.0.1";
    public int Port { get; set; } = 502;
    public int StationId { get; set; } = 1;
}

public class SiemensS7Config
{
    public string Ip { get; set; } = "192.168.0.1";
    public short Rack { get; set; } = 0;
    public short Slot { get; set; } = 1;
}

public class MitsubishiFxConfig
{
    public string PortName { get; set; } = "COM1";
    public int BaudRate { get; set; } = 9600;
}

public class DatabaseConfig
{
    public int RetentionDays { get; set; } = 90;
    public string BackupTime { get; set; } = "02:00:00";
}

public class AlarmConfig
{
    public double TemperatureHigh { get; set; } = 75.0;
    public double PressureLow { get; set; } = 0.1;
}

public class UIConfig
{
    public int RefreshIntervalMs { get; set; } = 500;
    public string Language { get; set; } = "zh-CN";
}

public class AppConfig
{
    public CommunicationConfig Communication { get; set; } = new();
    public DatabaseConfig Database { get; set; } = new();
    public AlarmConfig Alarm { get; set; } = new();
    public UIConfig UI { get; set; } = new();
}
