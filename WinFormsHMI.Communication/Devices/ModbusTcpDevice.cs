// 本项目为独立开发，参考了 PLC-CommunTools、HslCommunication 等开源项目的架构思想
using HslCommunication;
using HslCommunication.ModBus;
using WinFormsHMI.Core.Interfaces;
using WinFormsHMI.Core.Models;

namespace WinFormsHMI.Communication.Devices;

public class ModbusTcpDevice : IPlcCommunication
{
    private ModbusTcpNet _modbus;
    private readonly ModbusTcpConfig _config;
    private bool _isConnected;
    private readonly CommunicationStats _stats = new();

    public bool IsConnected => _isConnected;
    public CommunicationStats Stats => _stats;

    public event EventHandler<ConnectionChangedEventArgs>? ConnectionChanged;
    public event EventHandler<DataReceivedEventArgs>? DataReceived;

    public ModbusTcpDevice(ModbusTcpConfig config)
    {
        _config = config;
        _modbus = new ModbusTcpNet(config.Ip, config.Port, (byte)config.StationId);
    }

    private (byte stationId, string address) ParseAddress(string address)
    {
        var parts = address.Split('-');
        if (parts.Length == 2 && byte.TryParse(parts[0], out byte station))
            return (station, parts[1]);
        return (1, address);
    }

    public async Task<OperationResult> ConnectAsync()
    {
        var result = await Task.Run(() => _modbus.ConnectServer());
        if (result.IsSuccess)
        {
            _isConnected = true;
            ConnectionChanged?.Invoke(this, new ConnectionChangedEventArgs
            {
                IsConnected = true,
                Timestamp = DateTime.Now
            });
            return OperationResult.Success("Modbus TCP连接成功");
        }
        return OperationResult.Fail(result.Message);
    }

    public async Task<OperationResult> DisconnectAsync()
    {
        var result = await Task.Run(() => _modbus.ConnectClose());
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
            var (station, addr) = ParseAddress(address);
            _modbus.Station = station;

            OperateResult<byte[]> result;
            if (addr.StartsWith("3"))
                result = await Task.Run(() => _modbus.Read(addr, length));
            else
                result = await Task.Run(() => _modbus.Read(addr, length));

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
            var (station, addr) = ParseAddress(address);
            _modbus.Station = station;

            var result = await Task.Run(() => _modbus.ReadBool(addr));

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
            var (station, addr) = ParseAddress(address);
            _modbus.Station = station;

            var result = await Task.Run(() => _modbus.Write(addr, data));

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
            var (station, addr) = ParseAddress(address);
            _modbus.Station = station;

            var result = await Task.Run(() => _modbus.Write(addr, value));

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
            DeviceType = "Modbus TCP",
            IsRunning = _isConnected,
            Properties = new Dictionary<string, string>
            {
                ["IP"] = _config.Ip,
                ["Port"] = _config.Port.ToString(),
                ["StationId"] = _config.StationId.ToString()
            }
        });
    }

    public void Dispose()
    {
        _modbus?.ConnectClose();
        _modbus?.Dispose();
        GC.SuppressFinalize(this);
    }
}
