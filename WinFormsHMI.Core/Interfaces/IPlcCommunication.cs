// 本项目为独立开发，参考了 PLC-CommunTools、HslCommunication 等开源项目的架构思想

using WinFormsHMI.Core.Models;

namespace WinFormsHMI.Core.Interfaces;

public interface IPlcCommunication : IDisposable
{
    bool IsConnected { get; }
    event EventHandler<ConnectionChangedEventArgs> ConnectionChanged;
    event EventHandler<DataReceivedEventArgs> DataReceived;
    Task<OperationResult> ConnectAsync();
    Task<OperationResult> DisconnectAsync();
    Task<OperationResult<byte[]>> ReadAsync(string address, ushort length);
    Task<OperationResult> WriteAsync(string address, byte[] data);
    Task<OperationResult<bool>> ReadBoolAsync(string address);
    Task<OperationResult> WriteBoolAsync(string address, bool value);
    Task<DeviceInfo> GetDeviceInfoAsync();
}

public class ConnectionChangedEventArgs : EventArgs
{
    public bool IsConnected { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.Now;
}

public class DataReceivedEventArgs : EventArgs
{
    public string Address { get; set; } = string.Empty;
    public object? Value { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.Now;
}

public class DeviceInfo
{
    public string DeviceType { get; set; } = string.Empty;
    public string FirmwareVersion { get; set; } = string.Empty;
    public bool IsRunning { get; set; }
    public Dictionary<string, string> Properties { get; set; } = new();
}
