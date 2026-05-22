// 本项目为独立开发，参考了 PLC-CommunTools、HslCommunication 等开源项目的架构思想

using HslCommunication;
using HslCommunication.Profinet.Siemens;
using WinFormsHMI.Core.Interfaces;
using WinFormsHMI.Core.Models;

namespace WinFormsHMI.Communication.Devices;

public class SiemensS7Device : IPlcCommunication
{
    private SiemensS7Net _siemens;
    private readonly SiemensS7Config _config;
    private bool _isConnected;
    private readonly CommunicationStats _stats = new();

    public bool IsConnected => _isConnected;
    public CommunicationStats Stats => _stats;

    public event EventHandler<ConnectionChangedEventArgs>? ConnectionChanged;
    public event EventHandler<DataReceivedEventArgs>? DataReceived;

    public SiemensS7Device(SiemensS7Config config)
    {
        _config = config;
        _siemens = new SiemensS7Net(SiemensPLCS.S1200, config.Ip);
        _siemens.Rack = (byte)config.Rack;
        _siemens.Slot = (byte)config.Slot;
    }

    public async Task<OperationResult> ConnectAsync()
    {
        var result = await Task.Run(() => _siemens.ConnectServer());
        if (result.IsSuccess)
        {
            _isConnected = true;
            ConnectionChanged?.Invoke(this, new ConnectionChangedEventArgs
            {
                IsConnected = true,
                Timestamp = DateTime.Now
            });
            return OperationResult.Success("Siemens S7连接成功");
        }
        return OperationResult.Fail(result.Message);
    }

    public async Task<OperationResult> DisconnectAsync()
    {
        var result = await Task.Run(() => _siemens.ConnectClose());
        _isConnected = false;
        ConnectionChanged?.Invoke(this, new ConnectionChangedEventArgs
        {
            IsConnected = false,
            Timestamp = DateTime.Now
        });
        return OperationResult.Success("已断开");
    }

    public async Task<OperationResult<byte[]>> ReadAsync(string address, ushort length)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();

        try
        {
            var result = await Task.Run(() => _siemens.Read(address, length));

            sw.Stop();

            if (result.IsSuccess)
            {
                _stats.RecordSuccess(sw.ElapsedMilliseconds);
                return OperationResult<byte[]>.Success(result.Content);
            }

            _stats.RecordFailure();
            return OperationResult<byte[]>.Fail(result.Message);
        }
        catch (Exception ex)
        {
            sw.Stop();
            _stats.RecordFailure();
            return OperationResult<byte[]>.Fail(ex.Message);
        }
    }

    public async Task<OperationResult<bool>> ReadBoolAsync(string address)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();

        try
        {
            var result = await Task.Run(() => _siemens.ReadBool(address));

            sw.Stop();

            if (result.IsSuccess)
            {
                _stats.RecordSuccess(sw.ElapsedMilliseconds);
                return OperationResult<bool>.Success(result.Content);
            }

            _stats.RecordFailure();
            return OperationResult<bool>.Fail(result.Message);
        }
        catch (Exception ex)
        {
            sw.Stop();
            _stats.RecordFailure();
            return OperationResult<bool>.Fail(ex.Message);
        }
    }

    public async Task<OperationResult> WriteAsync(string address, byte[] data)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();

        try
        {
            var result = await Task.Run(() => _siemens.Write(address, data));

            sw.Stop();

            if (result.IsSuccess)
            {
                _stats.RecordSuccess(sw.ElapsedMilliseconds);
                DataReceived?.Invoke(this, new DataReceivedEventArgs
                {
                    Address = address,
                    Value = data,
                    Timestamp = DateTime.Now
                });
                return OperationResult.Success("写入成功");
            }

            _stats.RecordFailure();
            return OperationResult.Fail(result.Message);
        }
        catch (Exception ex)
        {
            sw.Stop();
            _stats.RecordFailure();
            return OperationResult.Fail(ex.Message);
        }
    }

    public async Task<OperationResult> WriteBoolAsync(string address, bool value)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();

        try
        {
            var result = await Task.Run(() => _siemens.Write(address, value));

            sw.Stop();

            if (result.IsSuccess)
            {
                _stats.RecordSuccess(sw.ElapsedMilliseconds);
                DataReceived?.Invoke(this, new DataReceivedEventArgs
                {
                    Address = address,
                    Value = value,
                    Timestamp = DateTime.Now
                });
                return OperationResult.Success("写入成功");
            }

            _stats.RecordFailure();
            return OperationResult.Fail(result.Message);
        }
        catch (Exception ex)
        {
            sw.Stop();
            _stats.RecordFailure();
            return OperationResult.Fail(ex.Message);
        }
    }

    public Task<DeviceInfo> GetDeviceInfoAsync()
    {
        return Task.FromResult(new DeviceInfo
        {
            DeviceType = "Siemens S7",
            IsRunning = _isConnected,
            Properties = new Dictionary<string, string>
            {
                ["IP"] = _config.Ip,
                ["Rack"] = _config.Rack.ToString(),
                ["Slot"] = _config.Slot.ToString()
            }
        });
    }

    public void Dispose()
    {
        _siemens?.ConnectClose();
        _siemens?.Dispose();
        GC.SuppressFinalize(this);
    }
}
