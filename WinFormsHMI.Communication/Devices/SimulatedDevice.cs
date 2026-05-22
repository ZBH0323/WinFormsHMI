// 本项目为独立开发，参考了 PLC-CommunTools、HslCommunication 等开源项目的架构思想
using System.Timers;
using WinFormsHMI.Core.Interfaces;
using WinFormsHMI.Core.Models;

namespace WinFormsHMI.Communication.Devices;

public class SimulatedDevice : IPlcCommunication
{
    private System.Timers.Timer? _timer;
    private readonly Dictionary<string, byte[]> _writeValues = new();
    private readonly bool[] _digitalInputs = new bool[8];
    private double _temperature = 25.0;
    private double _pressure = 0.5;
    private int _tickCount;
    private bool _isConnected;
    private readonly Random _random = new();
    private readonly CommunicationStats _stats = new();

    public bool IsConnected => _isConnected;
    public CommunicationStats Stats => _stats;

    public event EventHandler<ConnectionChangedEventArgs>? ConnectionChanged;
    public event EventHandler<DataReceivedEventArgs>? DataReceived;

    public SimulatedDevice()
    {
        for (int i = 0; i < 8; i++)
            _digitalInputs[i] = _random.Next(2) == 1;
    }

    private void OnTimerElapsed(object? sender, ElapsedEventArgs e)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();

        // Temperature random walk: +/-2 per tick, clamped 20-80
        _temperature += (_random.NextDouble() * 4 - 2);
        _temperature = Math.Clamp(_temperature, 20.0, 80.0);

        // Pressure random walk: +/-0.05 per tick, clamped 0-1.6
        _pressure += (_random.NextDouble() * 0.1 - 0.05);
        _pressure = Math.Clamp(_pressure, 0.0, 1.6);

        // Flip one random digital bit every 50 ticks (5 seconds)
        _tickCount++;
        if (_tickCount % 50 == 0)
        {
            int idx = _random.Next(8);
            _digitalInputs[idx] = !_digitalInputs[idx];
        }

        sw.Stop();
        _stats.RecordSuccess(sw.ElapsedMilliseconds);
    }

    public Task<OperationResult> ConnectAsync()
    {
        _timer = new System.Timers.Timer(100);
        _timer.Elapsed += OnTimerElapsed;
        _timer.AutoReset = true;
        _timer.Start();
        _isConnected = true;

        ConnectionChanged?.Invoke(this, new ConnectionChangedEventArgs
        {
            IsConnected = true,
            Timestamp = DateTime.Now
        });

        return Task.FromResult(OperationResult.Success("模拟设备已连接"));
    }

    public Task<OperationResult> DisconnectAsync()
    {
        _timer?.Stop();
        _timer?.Dispose();
        _timer = null;
        _isConnected = false;

        ConnectionChanged?.Invoke(this, new ConnectionChangedEventArgs
        {
            IsConnected = false,
            Timestamp = DateTime.Now
        });

        return Task.FromResult(OperationResult.Success("模拟设备已断开"));
    }

    public Task<OperationResult<byte[]>> ReadAsync(string address, ushort length)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();

        try
        {
            byte[] result;

            switch (address)
            {
                case "40001":
                    // Temperature as float
                    result = BitConverter.GetBytes((float)_temperature);
                    break;
                case "40002":
                    // Pressure as float
                    result = BitConverter.GetBytes((float)_pressure);
                    break;
                case string a when a.StartsWith("1000"):
                    // Digital inputs: "10001"-"10008"
                    int startIdx = int.Parse(a.Substring(4)) - 1;
                    if (startIdx >= 0 && startIdx < 8)
                    {
                        int count = Math.Min(length, 8 - startIdx);
                        bool[] bits = new bool[count];
                        Array.Copy(_digitalInputs, startIdx, bits, 0, count);
                        result = new byte[1] { 0 };
                        for (int i = 0; i < bits.Length && i < 8; i++)
                            if (bits[i]) result[0] |= (byte)(1 << i);
                    }
                    else
                    {
                        result = new byte[1] { 0 };
                    }
                    break;
                default:
                    // Check write cache
                    if (_writeValues.TryGetValue(address, out var cached))
                    {
                        result = cached;
                    }
                    else
                    {
                        result = new byte[length];
                    }
                    break;
            }

            sw.Stop();
            _stats.RecordSuccess(sw.ElapsedMilliseconds);

            return Task.FromResult(OperationResult<byte[]>.Success(result));
        }
        catch (Exception ex)
        {
            sw.Stop();
            _stats.RecordFailure();
            return Task.FromResult(OperationResult<byte[]>.Fail(ex.Message));
        }
    }

    public Task<OperationResult<bool>> ReadBoolAsync(string address)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();

        try
        {
            bool result;
            if (address.StartsWith("1000"))
            {
                int idx = int.Parse(address.Substring(4)) - 1;
                result = idx >= 0 && idx < 8 ? _digitalInputs[idx] : false;
            }
            else
            {
                result = false;
            }

            sw.Stop();
            _stats.RecordSuccess(sw.ElapsedMilliseconds);

            return Task.FromResult(OperationResult<bool>.Success(result));
        }
        catch (Exception ex)
        {
            sw.Stop();
            _stats.RecordFailure();
            return Task.FromResult(OperationResult<bool>.Fail(ex.Message));
        }
    }

    public Task<OperationResult> WriteAsync(string address, byte[] data)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();

        try
        {
            _writeValues[address] = data;

            sw.Stop();
            _stats.RecordSuccess(sw.ElapsedMilliseconds);

            DataReceived?.Invoke(this, new DataReceivedEventArgs
            {
                Address = address,
                Value = data,
                Timestamp = DateTime.Now
            });

            return Task.FromResult(OperationResult.Success("写入成功"));
        }
        catch (Exception ex)
        {
            sw.Stop();
            _stats.RecordFailure();
            return Task.FromResult(OperationResult.Fail(ex.Message));
        }
    }

    public Task<OperationResult> WriteBoolAsync(string address, bool value)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();

        try
        {
            if (address.StartsWith("1000"))
            {
                int idx = int.Parse(address.Substring(4)) - 1;
                if (idx >= 0 && idx < 8)
                    _digitalInputs[idx] = value;
            }

            _writeValues[address] = new byte[] { (byte)(value ? 1 : 0) };

            sw.Stop();
            _stats.RecordSuccess(sw.ElapsedMilliseconds);

            DataReceived?.Invoke(this, new DataReceivedEventArgs
            {
                Address = address,
                Value = value,
                Timestamp = DateTime.Now
            });

            return Task.FromResult(OperationResult.Success("写入成功"));
        }
        catch (Exception ex)
        {
            sw.Stop();
            _stats.RecordFailure();
            return Task.FromResult(OperationResult.Fail(ex.Message));
        }
    }

    public Task<DeviceInfo> GetDeviceInfoAsync()
    {
        return Task.FromResult(new DeviceInfo
        {
            DeviceType = "Simulated",
            IsRunning = _isConnected,
            Properties = new Dictionary<string, string>
            {
                ["Temperature"] = $"{_temperature:F2} °C",
                ["Pressure"] = $"{_pressure:F4} MPa",
                ["TickCount"] = _tickCount.ToString()
            }
        });
    }

    public void Dispose()
    {
        _timer?.Stop();
        _timer?.Dispose();
        _timer = null;
        GC.SuppressFinalize(this);
    }
}
