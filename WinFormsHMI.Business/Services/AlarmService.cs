// 本项目为独立开发，参考了 PLC-CommunTools、HslCommunication 等开源项目的架构思想

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using WinFormsHMI.Core.Global;
using WinFormsHMI.Core.Interfaces;
using WinFormsHMI.Core.Models;
using WinFormsHMI.DataAccess.Repositories;

namespace WinFormsHMI.Business.Services;

public class AlarmService : IAlarmService, IDisposable
{
    private readonly AlarmRepository _alarmRepo;
    private readonly LogRepository _logRepo;
    private readonly AlarmConfig _alarmConfig;
    private readonly ILogger<AlarmService> _logger;
    private double _currentTemperature = 25.0;
    private double _currentPressure = 1.0;
    private CancellationTokenSource? _cts;
    private readonly object _triggerLock = new();

    // Track triggered alarm codes to avoid rapid duplicate triggers
    private readonly Dictionary<string, DateTime> _recentTriggers = new();

    public event EventHandler<AlarmTriggeredEventArgs>? AlarmTriggered;

    public AlarmService(AlarmRepository alarmRepo, LogRepository logRepo, IConfiguration configuration, ILogger<AlarmService> logger)
    {
        _alarmRepo = alarmRepo;
        _logRepo = logRepo;
        _alarmConfig = configuration.GetSection("Alarm").Get<AlarmConfig>() ?? new AlarmConfig();
        _logger = logger;
    }

    public Task InitializeAsync()
    {
        _logger.LogInformation("AlarmService initializing with config - TempHigh: {TempHigh}°C, PressureLow: {PressLow} MPa",
            _alarmConfig.TemperatureHigh, _alarmConfig.PressureLow);

        _cts = new CancellationTokenSource();
        var token = _cts.Token;

        _ = Task.Run(async () =>
        {
            while (!token.IsCancellationRequested)
            {
                try
                {
                    await MonitoringCycle();
                    await Task.Delay(1000, token);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error in alarm monitoring cycle");
                    await LogSystemErrorAsync("AlarmMonitoring", "监控循环异常", ex.Message);
                }
            }
        }, token);

        _logger.LogInformation("AlarmService initialized");
        return Task.CompletedTask;
    }

    private async Task MonitoringCycle()
    {
        // Check data cache for temperature at address 40001
        if (GlobalVariables.DataCache.TryGetValue("40001", out var tempObj))
        {
            if (tempObj is double temp || (tempObj is IConvertible convertible && TryConvertToDouble(convertible, out temp)))
            {
                _currentTemperature = temp;
                if (temp > _alarmConfig.TemperatureHigh)
                {
                    await TriggerAlarmAsync("TEMP-HIGH", "Emergency",
                        $"温度过高: {temp:F1}°C (阈值: {_alarmConfig.TemperatureHigh}°C)",
                        "温度传感器");
                }
            }
        }
        // Check data cache for temperature at address D100 (Siemens-style)
        else if (GlobalVariables.DataCache.TryGetValue("D100", out var tempObj2))
        {
            if (tempObj2 is double temp2 || (tempObj2 is IConvertible convertible2 && TryConvertToDouble(convertible2, out temp2)))
            {
                _currentTemperature = temp2;
                if (temp2 > _alarmConfig.TemperatureHigh)
                {
                    await TriggerAlarmAsync("TEMP-HIGH", "Emergency",
                        $"温度过高: {temp2:F1}°C (阈值: {_alarmConfig.TemperatureHigh}°C)",
                        "温度传感器");
                }
            }
        }

        // Check data cache for pressure at address 40002
        if (GlobalVariables.DataCache.TryGetValue("40002", out var pressObj))
        {
            if (pressObj is double pressure || (pressObj is IConvertible pressConv && TryConvertToDouble(pressConv, out pressure)))
            {
                _currentPressure = pressure;
                if (pressure < _alarmConfig.PressureLow)
                {
                    await TriggerAlarmAsync("PRESS-LOW", "Important",
                        $"压力过低: {pressure:F2} MPa (阈值: {_alarmConfig.PressureLow} MPa)",
                        "压力传感器");
                }
            }
        }
    }

    private static bool TryConvertToDouble(IConvertible value, out double result)
    {
        try
        {
            result = Convert.ToDouble(value);
            return true;
        }
        catch
        {
            result = 0;
            return false;
        }
    }

    private async Task TriggerAlarmAsync(string code, string level, string message, string deviceName)
    {
        lock (_triggerLock)
        {
            // Suppress duplicate triggers of the same alarm code within 30 seconds
            if (_recentTriggers.TryGetValue(code, out var lastTrigger) &&
                (DateTime.Now - lastTrigger).TotalSeconds < 30)
            {
                return;
            }
            _recentTriggers[code] = DateTime.Now;

            // Clean up old entries from the recent triggers dictionary
            var expiredKeys = _recentTriggers
                .Where(kv => (DateTime.Now - kv.Value).TotalSeconds > 60)
                .Select(kv => kv.Key)
                .ToList();
            foreach (var key in expiredKeys)
            {
                _recentTriggers.Remove(key);
            }
        }

        // Build the alarm model
        var alarm = new AlarmModel
        {
            AlarmCode = code,
            Level = level,
            Title = $"报警: {code}",
            Message = message,
            DeviceName = deviceName,
            OccurredAt = DateTime.Now,
            IsAcknowledged = false
        };

        await _alarmRepo.InsertAsync(alarm);
        _logger.LogWarning("Alarm triggered: {Code} - {Message}", code, message);

        // Log to system log
        await LogSystemErrorAsync(code, message, null);

        // Fire event for UI notification
        AlarmTriggered?.Invoke(this, new AlarmTriggeredEventArgs { Alarm = alarm });

        // Play alert sound
        try
        {
            Console.Beep(800, 300);
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Failed to play alarm sound");
        }
    }

    public async Task AcknowledgeAlarmAsync(int alarmId, string username)
    {
        await _alarmRepo.AcknowledgeAsync(alarmId, username);
        await _logRepo.InsertOperationLogAsync(username, "AcknowledgeAlarm", $"确认报警 ID: {alarmId}");
        _logger.LogInformation("Alarm {Id} acknowledged by {User}", alarmId, username);
    }

    public async Task<List<AlarmModel>> GetAlarmsAsync(DateTime? from = null, DateTime? to = null,
        string? level = null, bool? isAcknowledged = null)
    {
        return await _alarmRepo.GetFilteredAsync(from, to, level, isAcknowledged);
    }

    public async Task ExportAlarmsAsync(string filePath, DateTime? from = null, DateTime? to = null)
    {
        var alarms = await _alarmRepo.GetFilteredAsync(from, to, null, null);

        using var writer = new StreamWriter(filePath, false, System.Text.Encoding.UTF8);

        // Write CSV header
        await writer.WriteLineAsync("ID,报警代码,级别,标题,消息,设备名称,是否已确认,确认人,确认时间,发生时间");

        foreach (var alarm in alarms)
        {
            var line = string.Join(",",
                EscapeCsvField(alarm.Id.ToString()),
                EscapeCsvField(alarm.AlarmCode),
                EscapeCsvField(alarm.Level),
                EscapeCsvField(alarm.Title),
                EscapeCsvField(alarm.Message),
                EscapeCsvField(alarm.DeviceName),
                EscapeCsvField(alarm.IsAcknowledged ? "是" : "否"),
                EscapeCsvField(alarm.AcknowledgedBy ?? ""),
                EscapeCsvField(alarm.AcknowledgedAt?.ToString("yyyy-MM-dd HH:mm:ss") ?? ""),
                EscapeCsvField(alarm.OccurredAt.ToString("yyyy-MM-dd HH:mm:ss"))
            );
            await writer.WriteLineAsync(line);
        }

        _logger.LogInformation("Exported {Count} alarms to {FilePath}", alarms.Count, filePath);
    }

    private static string EscapeCsvField(string field)
    {
        if (field.Contains(',') || field.Contains('"') || field.Contains('\n') || field.Contains('\r'))
        {
            return "\"" + field.Replace("\"", "\"\"") + "\"";
        }
        return field;
    }

    private async Task LogSystemErrorAsync(string code, string message, string? exception)
    {
        try
        {
            await _logRepo.InsertSystemLogAsync("Warning", $"[Alarm:{code}] {message}", exception);
        }
        catch
        {
            // Swallow logging failures to avoid cascading errors
        }
    }

    public void Dispose()
    {
        _cts?.Cancel();
        _cts?.Dispose();
        GC.SuppressFinalize(this);
    }
}
