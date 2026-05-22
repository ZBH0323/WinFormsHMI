// 本项目为独立开发，参考了 PLC-CommunTools、HslCommunication 等开源项目的架构思想

using WinFormsHMI.Communication;
using WinFormsHMI.Communication.Devices;
using WinFormsHMI.Core.Interfaces;

namespace WinFormsHMI.Tests;

public class CommunicationTests
{
    [Fact]
    public async Task SimulatedDevice_Connect_ShouldSetIsConnected()
    {
        using var device = new SimulatedDevice();
        Assert.False(device.IsConnected);

        await device.ConnectAsync();
        Assert.True(device.IsConnected);
    }

    [Fact]
    public async Task SimulatedDevice_ReadAnalog_ShouldReturnData()
    {
        using var device = new SimulatedDevice();
        await device.ConnectAsync();
        await Task.Delay(200); // 等待首次数据生成

        var result = await device.ReadAsync("40001", 2);
        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Data);
    }

    [Fact]
    public async Task SimulatedDevice_ReadBool_ShouldReturnBool()
    {
        using var device = new SimulatedDevice();
        await device.ConnectAsync();

        var result = await device.ReadBoolAsync("10001");
        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task SimulatedDevice_Disconnect_ShouldSetIsConnectedFalse()
    {
        using var device = new SimulatedDevice();
        await device.ConnectAsync();
        Assert.True(device.IsConnected);

        await device.DisconnectAsync();
        Assert.False(device.IsConnected);
    }

    [Fact]
    public async Task SimulatedDevice_Temperature_ShouldBeInRange()
    {
        using var device = new SimulatedDevice();
        await device.ConnectAsync();
        await Task.Delay(200); // 等待温度随机游走生成数据

        var result = await device.ReadAsync("40001", 2);
        Assert.True(result.IsSuccess);
        if (result.Data != null && result.Data.Length >= 4)
        {
            float temp = BitConverter.ToSingle(result.Data, 0);
            // 温度范围 20°C ~ 80°C
            Assert.InRange(temp, 20f, 80f);
        }
    }

    [Fact]
    public async Task SimulatedDevice_Pressure_ShouldBeInRange()
    {
        using var device = new SimulatedDevice();
        await device.ConnectAsync();
        await Task.Delay(200);

        var result = await device.ReadAsync("40002", 2);
        Assert.True(result.IsSuccess);
        if (result.Data != null && result.Data.Length >= 4)
        {
            float pressure = BitConverter.ToSingle(result.Data, 0);
            // 压力范围 0 ~ 1.6 MPa
            Assert.InRange(pressure, 0f, 1.6f);
        }
    }

    [Fact]
    public void CommunicationStats_ShouldTrackSuccessRate()
    {
        var stats = new CommunicationStats();
        stats.RecordSuccess(50);
        stats.RecordSuccess(30);
        stats.RecordFailure();

        Assert.Equal(3L, stats.TotalRequests);
        Assert.Equal(2L, stats.SuccessfulRequests);

        // AverageResponseTimeMs = totalResponseTime / totalRequests = (50+30) / 3 ≈ 26.67
        Assert.Equal(26.67, stats.AverageResponseTimeMs, 0.1);
        Assert.Equal(2.0 / 3.0 * 100, stats.SuccessRate, 0.1);
    }

    [Fact]
    public void CommunicationStats_InitialState_ShouldBeAllZeros()
    {
        var stats = new CommunicationStats();
        Assert.Equal(0L, stats.TotalRequests);
        Assert.Equal(0L, stats.SuccessfulRequests);
        Assert.Equal(100.0, stats.SuccessRate, 0.01); // 0/0 时默认 100%
        Assert.Equal(0.0, stats.AverageResponseTimeMs);
    }

    [Fact]
    public void CommunicationStats_Reset_ShouldClearAll()
    {
        var stats = new CommunicationStats();
        stats.RecordSuccess(10);
        stats.RecordFailure();
        Assert.Equal(2L, stats.TotalRequests);

        stats.Reset();
        Assert.Equal(0L, stats.TotalRequests);
        Assert.Equal(0L, stats.SuccessfulRequests);
    }

    [Fact]
    public async Task SimulatedDevice_WriteAsync_ShouldFireDataReceived()
    {
        using var device = new SimulatedDevice();
        DataReceivedEventArgs? receivedArgs = null;
        device.DataReceived += (s, e) => receivedArgs = e;
        await device.ConnectAsync();

        var result = await device.WriteAsync("40001", new byte[] { 0x41, 0x42 });
        Assert.True(result.IsSuccess);

        // DataReceived 事件在 WriteAsync 内部同步触发，无需额外等待
        Assert.NotNull(receivedArgs);
        Assert.Equal("40001", receivedArgs!.Address);
    }

    [Fact]
    public async Task SimulatedDevice_WriteBoolAsync_ShouldFireDataReceived()
    {
        using var device = new SimulatedDevice();
        DataReceivedEventArgs? receivedArgs = null;
        device.DataReceived += (s, e) => receivedArgs = e;
        await device.ConnectAsync();

        var result = await device.WriteBoolAsync("10001", true);
        Assert.True(result.IsSuccess);

        Assert.NotNull(receivedArgs);
        Assert.Equal("10001", receivedArgs!.Address);
        Assert.Equal(true, receivedArgs.Value);
    }

    [Fact]
    public async Task SimulatedDevice_ConnectionChanged_ShouldFireOnConnect()
    {
        using var device = new SimulatedDevice();
        ConnectionChangedEventArgs? eventArgs = null;
        device.ConnectionChanged += (s, e) => eventArgs = e;

        await device.ConnectAsync();

        Assert.NotNull(eventArgs);
        Assert.True(eventArgs!.IsConnected);
    }

    [Fact]
    public async Task SimulatedDevice_ConnectionChanged_ShouldFireOnDisconnect()
    {
        using var device = new SimulatedDevice();
        ConnectionChangedEventArgs? eventArgs = null;
        await device.ConnectAsync();

        device.ConnectionChanged += (s, e) => eventArgs = e;
        await device.DisconnectAsync();

        Assert.NotNull(eventArgs);
        Assert.False(eventArgs!.IsConnected);
    }

    [Fact]
    public async Task SimulatedDevice_GetDeviceInfo_ShouldReturnInfo()
    {
        using var device = new SimulatedDevice();
        await device.ConnectAsync();

        var info = await device.GetDeviceInfoAsync();
        Assert.Equal("Simulated", info.DeviceType);
        Assert.True(info.IsRunning);
    }

    [Fact]
    public async Task SimulatedDevice_GetDeviceInfo_WhenDisconnected_ShouldReflectState()
    {
        using var device = new SimulatedDevice();

        var info = await device.GetDeviceInfoAsync();
        Assert.Equal("Simulated", info.DeviceType);
        Assert.False(info.IsRunning);
    }

    [Fact]
    public async Task SimulatedDevice_ReadAsync_CachedWriteValue_ShouldReturnWrittenData()
    {
        using var device = new SimulatedDevice();
        await device.ConnectAsync();

        var writeData = new byte[] { 0xAA, 0xBB, 0xCC, 0xDD };
        await device.WriteAsync("49990", writeData);

        var readResult = await device.ReadAsync("49990", 4);
        Assert.True(readResult.IsSuccess);
        Assert.NotNull(readResult.Data);
        Assert.Equal(writeData, readResult.Data);
    }

    [Fact]
    public async Task SimulatedDevice_ReadBoolAsync_DigitalInput_ShouldReturnBool()
    {
        using var device = new SimulatedDevice();
        await device.ConnectAsync();

        for (int i = 1; i <= 8; i++)
        {
            var result = await device.ReadBoolAsync($"1000{i}");
            Assert.True(result.IsSuccess);
            // 布尔值只验证操作成功，值由随机初始化决定
        }
    }

    [Fact]
    public async Task SimulatedDevice_Stats_ShouldTrackReadOperations()
    {
        using var device = new SimulatedDevice();
        await device.ConnectAsync();

        var initialTotal = device.Stats.TotalRequests;
        await device.ReadAsync("40001", 4);
        await device.ReadAsync("40002", 4);

        Assert.Equal(initialTotal + 2, device.Stats.TotalRequests);
        Assert.Equal(initialTotal + 2, device.Stats.SuccessfulRequests);
    }

    [Fact]
    public async Task SimulatedDevice_Dispose_ShouldCleanUp()
    {
        var device = new SimulatedDevice();
        await device.ConnectAsync();
        Assert.True(device.IsConnected);

        device.Dispose();
        Assert.False(device.IsConnected);
    }
}
