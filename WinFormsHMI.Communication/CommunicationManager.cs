// 本项目为独立开发，参考了 PLC-CommunTools、HslCommunication 等开源项目的架构思想
using System.Collections.Concurrent;
using Microsoft.Extensions.Configuration;
using WinFormsHMI.Communication.Devices;
using WinFormsHMI.Core.Global;
using WinFormsHMI.Core.Interfaces;
using WinFormsHMI.Core.Models;

namespace WinFormsHMI.Communication;

public class CommunicationManager : IDisposable
{
    // Singleton: DI creates the instance, static accessor returns the DI-created instance
    private static CommunicationManager? _instance;
    public static CommunicationManager Instance => _instance ?? throw new InvalidOperationException(
        "CommunicationManager 尚未初始化。请通过 DI 注册后使用。");

    private IPlcCommunication? _currentDevice;
    private CommunicationConfig? _config;
    private CancellationTokenSource? _heartbeatCts;
    private CancellationTokenSource? _pollingCts;
    private readonly object _deviceLock = new();
    private bool _disposed;

    private const int HeartbeatIntervalMs = 5000;
    private const int MaxConsecutiveFailures = 3;
    private int _heartbeatFailures;

    private static readonly int[] BackoffDelaysMs = { 1000, 2000, 4000, 8000, 16000, 30000 };

    public IPlcCommunication? CurrentDevice => _currentDevice;
    public CommunicationConfig? CurrentConfig => _config;
    public CommunicationStats Stats { get; } = new();

    public event EventHandler<ConnectionChangedEventArgs>? ConnectionChanged;
    public event EventHandler<DataReceivedEventArgs>? DataReceived;

    public CommunicationManager()
    {
        _instance = this;
    }

    public async Task InitializeAsync(IConfiguration configuration)
    {
        var appConfig = new AppConfig();
        configuration.Bind(appConfig);
        _config = appConfig.Communication;

        await SwitchDriverAsync(_config.Driver);
    }

    public async Task SwitchDriverAsync(string driverName)
    {
        lock (_deviceLock)
        {
            UnsubscribeDeviceEvents();
            _currentDevice?.Dispose();
            _currentDevice = null;
        }

        _currentDevice = CreateDevice(driverName);

        if (_currentDevice != null)
        {
            SubscribeDeviceEvents();
            await _currentDevice.ConnectAsync();

            if (_currentDevice.IsConnected)
            {
                _heartbeatFailures = 0;
                StartHeartbeat();
                StartDataPolling();
            }
        }
    }

    public async Task<OperationResult> ConnectAsync()
    {
        if (_currentDevice == null)
            return OperationResult.Fail("未配置通信设备");

        var result = await _currentDevice.ConnectAsync();
        if (result.IsSuccess)
        {
            _heartbeatFailures = 0;
            StartHeartbeat();
            StartDataPolling();
        }
        return result;
    }

    public async Task<OperationResult> DisconnectAsync()
    {
        StopHeartbeat();
        StopDataPolling();

        if (_currentDevice == null)
            return OperationResult.Success("已断开");

        return await _currentDevice.DisconnectAsync();
    }

    public async Task<OperationResult<byte[]>> ReadAsync(string address, ushort length)
    {
        if (_currentDevice == null)
            return OperationResult<byte[]>.Fail("未配置通信设备");

        var sw = System.Diagnostics.Stopwatch.StartNew();
        var result = await _currentDevice.ReadAsync(address, length);
        sw.Stop();

        if (result.IsSuccess)
            Stats.RecordSuccess(sw.ElapsedMilliseconds);
        else
            Stats.RecordFailure();

        return result;
    }

    public async Task<OperationResult> WriteAsync(string address, byte[] data)
    {
        if (_currentDevice == null)
            return OperationResult.Fail("未配置通信设备");

        var sw = System.Diagnostics.Stopwatch.StartNew();
        var result = await _currentDevice.WriteAsync(address, data);
        sw.Stop();

        if (result.IsSuccess)
            Stats.RecordSuccess(sw.ElapsedMilliseconds);
        else
            Stats.RecordFailure();

        return result;
    }

    public async Task<DeviceInfo?> GetDeviceInfoAsync()
    {
        if (_currentDevice == null)
            return null;

        return await _currentDevice.GetDeviceInfoAsync();
    }

    private IPlcCommunication? CreateDevice(string driverName)
    {
        return driverName switch
        {
            "Simulated" => new SimulatedDevice(),
            "ModbusTcp" when _config?.ModbusTcp != null => new ModbusTcpDevice(_config.ModbusTcp),
            "SiemensS7" when _config?.SiemensS7 != null => new SiemensS7Device(_config.SiemensS7),
            "MitsubishiFx" when _config?.MitsubishiFx != null => new MitsubishiFxDevice(_config.MitsubishiFx),
            _ => null
        };
    }

    private void SubscribeDeviceEvents()
    {
        if (_currentDevice == null) return;
        _currentDevice.ConnectionChanged += OnDeviceConnectionChanged;
        _currentDevice.DataReceived += OnDeviceDataReceived;
    }

    private void UnsubscribeDeviceEvents()
    {
        if (_currentDevice == null) return;
        _currentDevice.ConnectionChanged -= OnDeviceConnectionChanged;
        _currentDevice.DataReceived -= OnDeviceDataReceived;
    }

    private void OnDeviceConnectionChanged(object? sender, ConnectionChangedEventArgs e)
    {
        ConnectionChanged?.Invoke(this, e);
    }

    private void OnDeviceDataReceived(object? sender, DataReceivedEventArgs e)
    {
        DataReceived?.Invoke(this, e);
    }

    private void StartHeartbeat()
    {
        StopHeartbeat();
        _heartbeatCts = new CancellationTokenSource();
        var token = _heartbeatCts.Token;
        _ = Task.Run(() => HeartbeatLoopAsync(token));
    }

    private void StopHeartbeat()
    {
        _heartbeatCts?.Cancel();
        _heartbeatCts?.Dispose();
        _heartbeatCts = null;
    }

    private async Task HeartbeatLoopAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested && _currentDevice != null)
        {
            try
            {
                await Task.Delay(HeartbeatIntervalMs, token);

                if (_currentDevice == null || !_currentDevice.IsConnected)
                    continue;

                var result = await _currentDevice.ReadAsync("40001", 4);

                if (result.IsSuccess)
                {
                    Interlocked.Exchange(ref _heartbeatFailures, 0);
                }
                else
                {
                    int failures = Interlocked.Increment(ref _heartbeatFailures);
                    if (failures >= MaxConsecutiveFailures)
                    {
                        System.Diagnostics.Debug.WriteLine($"[Heartbeat] {MaxConsecutiveFailures} consecutive failures, reconnecting...");
                        await ReconnectAsync(token);
                    }
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[Heartbeat] Error: {ex.Message}");
                int failures = Interlocked.Increment(ref _heartbeatFailures);
                if (failures >= MaxConsecutiveFailures)
                {
                    await ReconnectAsync(token);
                }
            }
        }
    }

    private async Task ReconnectAsync(CancellationToken token)
    {
        int attempt = 0;

        while (!token.IsCancellationRequested && _currentDevice != null)
        {
            try
            {
                int delayMs = attempt < BackoffDelaysMs.Length
                    ? BackoffDelaysMs[attempt]
                    : BackoffDelaysMs[^1];

                System.Diagnostics.Debug.WriteLine($"[Reconnect] Attempt {attempt + 1}, waiting {delayMs}ms...");
                await Task.Delay(delayMs, token);

                await _currentDevice.DisconnectAsync();
                await Task.Delay(500, token);
                var result = await _currentDevice.ConnectAsync();

                if (result.IsSuccess)
                {
                    System.Diagnostics.Debug.WriteLine("[Reconnect] Success!");
                    Interlocked.Exchange(ref _heartbeatFailures, 0);
                    SubscribeDeviceEvents();
                    return;
                }

                System.Diagnostics.Debug.WriteLine($"[Reconnect] Failed: {result.Message}");
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[Reconnect] Error: {ex.Message}");
            }

            attempt++;
        }
    }

    public void StartDataPolling()
    {
        StopDataPolling();
        _pollingCts = new CancellationTokenSource();
        var token = _pollingCts.Token;
        _ = Task.Run(() => DataPollingLoopAsync(token));
    }

    public void StopDataPolling()
    {
        _pollingCts?.Cancel();
        _pollingCts?.Dispose();
        _pollingCts = null;
    }

    private async Task DataPollingLoopAsync(CancellationToken token)
    {
        var pollingAddresses = new Dictionary<string, ushort>
        {
            ["40001"] = 4,
            ["40002"] = 4,
        };

        for (int i = 1; i <= 8; i++)
        {
            pollingAddresses[$"1000{i}"] = 1;
        }

        while (!token.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(500, token);

                if (_currentDevice == null || !_currentDevice.IsConnected)
                    continue;

                foreach (var (address, length) in pollingAddresses)
                {
                    if (token.IsCancellationRequested) break;

                    var result = await _currentDevice.ReadAsync(address, length);
                    if (result.IsSuccess && result.Data != null)
                    {
                        GlobalVariables.DataCache[address] = result.Data;
                    }

                    if (address.StartsWith("1000"))
                    {
                        var boolResult = await _currentDevice.ReadBoolAsync(address);
                        if (boolResult.IsSuccess)
                        {
                            GlobalVariables.DataCache[$"{address}_bool"] = boolResult.Data!;
                        }
                    }
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[Polling] Error: {ex.Message}");
            }
        }
    }

    public void AddPollingAddress(string address, ushort length)
    {
        StopDataPolling();
        StartDataPolling();
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        StopHeartbeat();
        StopDataPolling();

        lock (_deviceLock)
        {
            UnsubscribeDeviceEvents();
            _currentDevice?.Dispose();
            _currentDevice = null;
        }

        GC.SuppressFinalize(this);
    }
}
