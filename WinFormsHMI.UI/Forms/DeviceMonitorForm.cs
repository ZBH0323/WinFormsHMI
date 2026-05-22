// 本项目为独立开发，参考了 PLC-CommunTools、HslCommunication 等开源项目的架构思想

using System.Windows.Forms;
using WinFormsHMI.Communication;
using WinFormsHMI.Core.Global;
using WinFormsHMI.Core.Interfaces;
using WinFormsHMI.Core.Models;
using WinFormsHMI.UI.UserControls;

namespace WinFormsHMI.UI.Forms;

public class DeviceMonitorForm : Form
{
    private readonly IAlarmService _alarmService;
    private readonly IProductionService _productionService;
    private readonly CommunicationManager _communicationManager;
    private readonly System.Windows.Forms.Timer _refreshTimer;

    private readonly DeviceStatusCard _cardTemperature;
    private readonly DeviceStatusCard _cardPressure;
    private readonly DeviceStatusCard _cardProduction;
    private readonly DeviceStatusCard _cardStatus;
    private readonly RealTimeCurve _realTimeCurve;
    private readonly Label _lblConnectionStatus;

    public DeviceMonitorForm(IAlarmService alarmService, IProductionService productionService)
    {
        _alarmService = alarmService ?? throw new ArgumentNullException(nameof(alarmService));
        _productionService = productionService ?? throw new ArgumentNullException(nameof(productionService));
        _communicationManager = CommunicationManager.Instance;

        this.Text = "设备监控";
        this.Size = new Size(1280, 800);
        this.StartPosition = FormStartPosition.CenterScreen;
        this.DoubleBuffered = true;
        this.SetStyle(ControlStyles.DoubleBuffer | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint, true);

        // ---- Connection status bar at top ----
        var statusBar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 28,
            BackColor = Color.FromArgb(240, 240, 240)
        };

        _lblConnectionStatus = new Label
        {
            Text = "连接状态: --",
            Location = new Point(10, 5),
            Size = new Size(300, 18),
            Font = new Font("Microsoft YaHei", 9)
        };

        var lblStats = new Label
        {
            Text = "通信统计: --",
            Location = new Point(400, 5),
            Size = new Size(600, 18),
            Font = new Font("Microsoft YaHei", 9)
        };

        statusBar.Controls.Add(_lblConnectionStatus);
        statusBar.Controls.Add(lblStats);
        this.Controls.Add(statusBar);

        // ---- Top section: 2x2 panel of DeviceStatusCards ----
        var topPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 250,
            ColumnCount = 4,
            RowCount = 1,
            Padding = new Padding(5),
            BackColor = Color.White
        };
        topPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
        topPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
        topPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
        topPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
        this.Controls.Add(topPanel);

        _cardTemperature = new DeviceStatusCard
        {
            CardTitle = "温度",
            DisplayValue = "--.--",
            Unit = "°C",
            Dock = DockStyle.Fill
        };

        _cardPressure = new DeviceStatusCard
        {
            CardTitle = "压力",
            DisplayValue = "--.--",
            Unit = "MPa",
            Dock = DockStyle.Fill
        };

        _cardProduction = new DeviceStatusCard
        {
            CardTitle = "生产计数",
            DisplayValue = "0",
            Unit = "件",
            Dock = DockStyle.Fill
        };

        _cardStatus = new DeviceStatusCard
        {
            CardTitle = "设备状态",
            DisplayValue = "待机",
            Unit = "",
            Dock = DockStyle.Fill
        };

        topPanel.Controls.Add(_cardTemperature, 0, 0);
        topPanel.Controls.Add(_cardPressure, 1, 0);
        topPanel.Controls.Add(_cardProduction, 2, 0);
        topPanel.Controls.Add(_cardStatus, 3, 0);

        // ---- Bottom section: RealTimeCurve chart ----
        _realTimeCurve = new RealTimeCurve
        {
            Dock = DockStyle.Fill
        };
        this.Controls.Add(_realTimeCurve);

        // ---- Timer for periodic refresh ----
        _refreshTimer = new System.Windows.Forms.Timer
        {
            Interval = 500
        };
        _refreshTimer.Tick += RefreshTimer_Tick;
        _refreshTimer.Start();

        // ---- Subscribe to alarm events ----
        _alarmService.AlarmTriggered += OnAlarmTriggered;

        // ---- Subscribe to production events ----
        _productionService.ProductionUpdated += OnProductionUpdated;

        // ---- Update connection status initially ----
        UpdateConnectionStatus();
    }

    private void RefreshTimer_Tick(object? sender, EventArgs e)
    {
        try
        {
            // Read temperature from DataCache (byte[] → float)
            if (GlobalVariables.DataCache.TryGetValue("40001", out var tempObj) &&
                tempObj is byte[] tempBytes && tempBytes.Length >= 4)
            {
                float temperature = BitConverter.ToSingle(tempBytes, 0);
                _cardTemperature.DisplayValue = temperature.ToString("F2");
                _cardTemperature.SetAlarm(temperature > 75.0f || temperature < 5.0f);
                _realTimeCurve.AddDataPoint(temperature, float.NaN);
            }

            // Read pressure from DataCache (byte[] → float)
            if (GlobalVariables.DataCache.TryGetValue("40002", out var pressObj) &&
                pressObj is byte[] pressBytes && pressBytes.Length >= 4)
            {
                float pressure = BitConverter.ToSingle(pressBytes, 0);
                _cardPressure.DisplayValue = pressure.ToString("F3");
                _cardPressure.SetAlarm(pressure < 0.1f || pressure > 1.8f);
                _realTimeCurve.AddDataPointPressure(pressure);
            }

            // Update connection and card status
            UpdateConnectionStatus();
        }
        catch
        {
            // Silently ignore timer callback errors
        }
    }

    private void UpdateConnectionStatus()
    {
        if (_communicationManager.CurrentDevice?.IsConnected == true)
        {
            _lblConnectionStatus.Text = $"连接状态: 已连接 ({_communicationManager.CurrentConfig?.Driver ?? "未知"})";
            _lblConnectionStatus.ForeColor = Color.Green;
            _cardStatus.DisplayValue = "运行中";
            _cardStatus.SetAlarm(false);
        }
        else
        {
            _lblConnectionStatus.Text = "连接状态: 未连接";
            _lblConnectionStatus.ForeColor = Color.Red;
            _cardStatus.DisplayValue = "已停止";
            _cardStatus.SetAlarm(true);
        }
    }

    private void OnAlarmTriggered(object? sender, AlarmTriggeredEventArgs e)
    {
        if (this.InvokeRequired)
        {
            this.BeginInvoke(() => OnAlarmTriggered(sender, e));
            return;
        }

        var alarm = e.Alarm;
        _cardStatus.SetAlarm(true);

        MessageBox.Show(
            $"报警: {alarm.Title}\n详情: {alarm.Message}\n级别: {alarm.Level}\n时间: {alarm.OccurredAt:yyyy-MM-dd HH:mm:ss}",
            "报警通知",
            MessageBoxButtons.OK,
            alarm.Level == "Emergency" ? MessageBoxIcon.Error :
            alarm.Level == "Important" ? MessageBoxIcon.Warning :
            MessageBoxIcon.Information);
    }

    private void OnProductionUpdated(object? sender, DataUpdatedEventArgs e)
    {
        if (this.InvokeRequired)
        {
            this.BeginInvoke(() => OnProductionUpdated(sender, e));
            return;
        }

        if (e.DataType == "ProductCount" && e.Value is int count)
        {
            _cardProduction.DisplayValue = count.ToString();
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        _refreshTimer.Stop();
        _refreshTimer.Tick -= RefreshTimer_Tick;

        _alarmService.AlarmTriggered -= OnAlarmTriggered;
        _productionService.ProductionUpdated -= OnProductionUpdated;

        base.OnFormClosing(e);
    }
}
