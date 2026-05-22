// 本项目为独立开发，参考了 PLC-CommunTools、HslCommunication 等开源项目的架构思想
using HslCommunication;
using HslCommunication.Profinet.Melsec;
using WinFormsHMI.Core.Interfaces;
using WinFormsHMI.Core.Models;

namespace WinFormsHMI.Communication.Devices;

public class MitsubishiFxDevice : IPlcCommunication
{
    private MelsecFxSerial _melsec;
    private readonly MitsubishiFxConfig _config;
    private bool _isConnected;
    private readonly CommunicationStats _stats = new();

    public bool IsConnected => _isConnected;
    public CommunicationStats Stats => _stats;

    public event EventHandler<ConnectionChangedEventArgs>? ConnectionChanged;
    public event EventHandler<DataReceivedEventArgs>? DataReceived;

    public MitsubishiFxDevice(MitsubishiFxConfig config)
    {
        _config = config;
        _melsec = new MelsecFxSerial();
        _melsec.SerialPortInni(sp =>
        {
            sp.PortName = config.PortName;
            sp.BaudRate = config.BaudRate;
        });
    }

    public async Task<OperationResult> ConnectAsync()
    {
        var result = await Task.Run(() => _melsec.Open());
        if (result.IsSuccess)
        {
            _isConnected = true;
            ConnectionChanged?.Invoke(this, new ConnectionChangedEventArgs
            {
                IsConnected = true,
                Timestamp = DateTime.Now
            });
            return OperationResult.Success("Mitsubishi FX串口连接成功");
        }
        return OperationResult.Fail(result.Message);
    }

    public async Task<OperationResult> DisconnectAsync()
    {
        await Task.Run(() => _melsec.Close());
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
            var result = await Task.Run(() => _melsec.Read(address, length));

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
            var result = await Task.Run(() => _melsec.ReadBool(address));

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
            var result = await Task.Run(() => _melsec.Write(address, data));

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
            var result = await Task.Run(() => _melsec.Write(address, value));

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
            DeviceType = "Mitsubishi FX Serial",
            IsRunning = _isConnected,
            Properties = new Dictionary<string, string>
            {
                ["PortName"] = _config.PortName,
                ["BaudRate"] = _config.BaudRate.ToString()
            }
        });
    }

    public void Dispose()
    {
        _melsec?.Close();
        _melsec?.Dispose();
        GC.SuppressFinalize(this);
    }
}
