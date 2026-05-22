// 本项目为独立开发，参考了 PLC-CommunTools、HslCommunication 等开源项目的架构思想

using System.IO;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using WinFormsHMI.Core.Models;

namespace WinFormsHMI.UI.Forms;

public partial class ConfigForm : Form
{
    private readonly IConfiguration _configuration;
    private AppConfig _appConfig = new();

    private TabControl _tabControl;
    private TabPage _tabCommunication, _tabAlarm, _tabSystem, _tabLanguage;
    private Button _btnSave, _btnCancel;

    // Communication tab controls
    private ComboBox _cmbDriver;
    private GroupBox _grpModbusTcp, _grpSiemensS7, _grpMitsubishiFx;
    private TextBox _txtModbusIp, _txtSiemensIp;
    private NumericUpDown _nudModbusPort, _nudModbusStation;
    private NumericUpDown _nudSiemensRack, _nudSiemensSlot;
    private ComboBox _cmbFxPortName, _cmbFxBaudRate;

    // Alarm tab controls
    private NumericUpDown _nudTemperatureHigh, _nudPressureLow;

    // System tab controls
    private NumericUpDown _nudRefreshInterval, _nudRetentionDays;

    // Language tab controls
    private ComboBox _cmbLanguage;

    private StatusStrip _statusStrip;
    private ToolStripStatusLabel _lblStatus;

    public ConfigForm(IConfiguration configuration)
    {
        _configuration = configuration;
        InitializeComponent();
        LoadConfiguration();
    }

    private void InitializeComponent()
    {
        this.Text = "系统配置";
        this.Size = new Size(700, 560);
        this.MinimumSize = new Size(600, 450);
        this.StartPosition = FormStartPosition.CenterParent;
        this.FormBorderStyle = FormBorderStyle.FixedDialog;
        this.MaximizeBox = false;
        this.MinimizeBox = false;
        this.SetStyle(ControlStyles.DoubleBuffer | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint, true);
        this.DoubleBuffered = true;

        // ===== TabControl =====
        _tabControl = new TabControl
        {
            Location = new Point(12, 12),
            Size = new Size(660, 420),
            Font = new Font(this.Font.FontFamily, 10f)
        };

        // ---- Tab: Communication ----
        _tabCommunication = new TabPage("通信设置");
        _tabCommunication.Padding = new Padding(12);
        BuildCommunicationTab();

        // ---- Tab: Alarm ----
        _tabAlarm = new TabPage("报警阈值");
        _tabAlarm.Padding = new Padding(12);
        BuildAlarmTab();

        // ---- Tab: System ----
        _tabSystem = new TabPage("系统参数");
        _tabSystem.Padding = new Padding(12);
        BuildSystemTab();

        // ---- Tab: Language ----
        _tabLanguage = new TabPage("语言");
        _tabLanguage.Padding = new Padding(12);
        BuildLanguageTab();

        _tabControl.TabPages.AddRange(new[] { _tabCommunication, _tabAlarm, _tabSystem, _tabLanguage });

        // ===== Bottom Buttons =====
        _btnSave = new Button
        {
            Text = "保存配置",
            Location = new Point(470, 445),
            Size = new Size(100, 40),
            BackColor = Color.SteelBlue,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font(this.Font.FontFamily, 10f, FontStyle.Bold),
            UseVisualStyleBackColor = false,
            Cursor = Cursors.Hand
        };
        _btnSave.FlatAppearance.BorderSize = 0;
        _btnSave.Click += async (s, e) => await SaveConfigurationAsync();

        _btnCancel = new Button
        {
            Text = "取消",
            Location = new Point(580, 445),
            Size = new Size(90, 40),
            FlatStyle = FlatStyle.Flat,
            Font = new Font(this.Font.FontFamily, 10f),
            UseVisualStyleBackColor = true,
            Cursor = Cursors.Hand
        };
        _btnCancel.FlatAppearance.BorderSize = 0;
        _btnCancel.Click += (s, e) => this.Close();

        // ===== Status Strip =====
        _statusStrip = new StatusStrip { BackColor = Color.FromArgb(245, 245, 245) };
        _lblStatus = new ToolStripStatusLabel
        {
            Text = "就绪",
            ForeColor = Color.Gray,
            Font = new Font(this.Font.FontFamily, 9f)
        };
        _statusStrip.Items.Add(_lblStatus);

        // Add controls
        this.Controls.Add(_tabControl);
        this.Controls.Add(_btnSave);
        this.Controls.Add(_btnCancel);
        this.Controls.Add(_statusStrip);
    }

    private void BuildCommunicationTab()
    {
        int y = 15;

        var lblDriver = new Label
        {
            Text = "驱动类型:",
            Location = new Point(15, y),
            Size = new Size(80, 28),
            TextAlign = ContentAlignment.MiddleRight
        };

        _cmbDriver = new ComboBox
        {
            Location = new Point(100, y),
            Size = new Size(180, 28),
            DropDownStyle = ComboBoxStyle.DropDownList
        };
        _cmbDriver.Items.AddRange(new object[] { "Simulated", "ModbusTcp", "SiemensS7", "MitsubishiFx" });
        _cmbDriver.SelectedIndex = 0;
        _cmbDriver.SelectedIndexChanged += OnDriverChanged;

        y += 50;

        // ModbusTCP GroupBox
        _grpModbusTcp = new GroupBox
        {
            Text = "Modbus TCP 参数",
            Location = new Point(15, y),
            Size = new Size(610, 155)
        };

        var lblModbusIp = new Label
        {
            Text = "IP 地址:",
            Location = new Point(20, 35),
            Size = new Size(70, 25),
            TextAlign = ContentAlignment.MiddleRight
        };
        _txtModbusIp = new TextBox { Location = new Point(100, 35), Size = new Size(160, 25), Text = "127.0.0.1" };

        var lblModbusPort = new Label
        {
            Text = "端口:",
            Location = new Point(280, 35),
            Size = new Size(50, 25),
            TextAlign = ContentAlignment.MiddleRight
        };
        _nudModbusPort = new NumericUpDown
        {
            Location = new Point(335, 35),
            Size = new Size(80, 25),
            Minimum = 1,
            Maximum = 65535,
            Value = 502
        };

        var lblModbusStation = new Label
        {
            Text = "站号:",
            Location = new Point(20, 70),
            Size = new Size(70, 25),
            TextAlign = ContentAlignment.MiddleRight
        };
        _nudModbusStation = new NumericUpDown
        {
            Location = new Point(100, 70),
            Size = new Size(80, 25),
            Minimum = 0,
            Maximum = 255,
            Value = 1
        };

        _grpModbusTcp.Controls.AddRange(new Control[] { lblModbusIp, _txtModbusIp, lblModbusPort, _nudModbusPort, lblModbusStation, _nudModbusStation });

        // Siemens S7 GroupBox
        _grpSiemensS7 = new GroupBox
        {
            Text = "Siemens S7 参数",
            Location = new Point(15, y),
            Size = new Size(610, 155),
            Visible = false
        };

        var lblSiemensIp = new Label
        {
            Text = "IP 地址:",
            Location = new Point(20, 35),
            Size = new Size(70, 25),
            TextAlign = ContentAlignment.MiddleRight
        };
        _txtSiemensIp = new TextBox { Location = new Point(100, 35), Size = new Size(160, 25), Text = "192.168.0.1" };

        var lblSiemensRack = new Label
        {
            Text = "Rack:",
            Location = new Point(280, 35),
            Size = new Size(50, 25),
            TextAlign = ContentAlignment.MiddleRight
        };
        _nudSiemensRack = new NumericUpDown
        {
            Location = new Point(335, 35),
            Size = new Size(80, 25),
            Minimum = 0,
            Maximum = 31,
            Value = 0
        };

        var lblSiemensSlot = new Label
        {
            Text = "Slot:",
            Location = new Point(20, 70),
            Size = new Size(70, 25),
            TextAlign = ContentAlignment.MiddleRight
        };
        _nudSiemensSlot = new NumericUpDown
        {
            Location = new Point(100, 70),
            Size = new Size(80, 25),
            Minimum = 0,
            Maximum = 31,
            Value = 1
        };

        _grpSiemensS7.Controls.AddRange(new Control[] { lblSiemensIp, _txtSiemensIp, lblSiemensRack, _nudSiemensRack, lblSiemensSlot, _nudSiemensSlot });

        // Mitsubishi FX GroupBox
        _grpMitsubishiFx = new GroupBox
        {
            Text = "Mitsubishi FX 参数",
            Location = new Point(15, y),
            Size = new Size(610, 155),
            Visible = false
        };

        var lblFxPort = new Label
        {
            Text = "串口:",
            Location = new Point(20, 35),
            Size = new Size(70, 25),
            TextAlign = ContentAlignment.MiddleRight
        };
        _cmbFxPortName = new ComboBox
        {
            Location = new Point(100, 35),
            Size = new Size(120, 25),
            DropDownStyle = ComboBoxStyle.DropDownList
        };
        _cmbFxPortName.Items.AddRange(new object[] { "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8" });
        _cmbFxPortName.SelectedIndex = 0;

        var lblFxBaud = new Label
        {
            Text = "波特率:",
            Location = new Point(240, 35),
            Size = new Size(60, 25),
            TextAlign = ContentAlignment.MiddleRight
        };
        _cmbFxBaudRate = new ComboBox
        {
            Location = new Point(305, 35),
            Size = new Size(120, 25),
            DropDownStyle = ComboBoxStyle.DropDownList
        };
        _cmbFxBaudRate.Items.AddRange(new object[] { "4800", "9600", "19200", "38400", "57600", "115200" });
        _cmbFxBaudRate.SelectedIndex = 1;

        _grpMitsubishiFx.Controls.AddRange(new Control[] { lblFxPort, _cmbFxPortName, lblFxBaud, _cmbFxBaudRate });

        _tabCommunication.Controls.AddRange(new Control[]
        {
            lblDriver, _cmbDriver,
            _grpModbusTcp, _grpSiemensS7, _grpMitsubishiFx
        });
    }

    private void OnDriverChanged(object? sender, EventArgs e)
    {
        string driver = _cmbDriver.SelectedItem?.ToString() ?? "Simulated";
        _grpModbusTcp.Visible = driver == "ModbusTcp";
        _grpSiemensS7.Visible = driver == "SiemensS7";
        _grpMitsubishiFx.Visible = driver == "MitsubishiFx";
    }

    private void BuildAlarmTab()
    {
        var grpAlarm = new GroupBox
        {
            Text = "报警阈值设置",
            Location = new Point(15, 15),
            Size = new Size(610, 180),
            Font = new Font(this.Font.FontFamily, 9.5f)
        };

        var lblTempHigh = new Label
        {
            Text = "温度上限 (degrees-C):",
            Location = new Point(20, 40),
            Size = new Size(160, 28),
            TextAlign = ContentAlignment.MiddleRight
        };
        _nudTemperatureHigh = new NumericUpDown
        {
            Location = new Point(195, 40),
            Size = new Size(100, 28),
            Minimum = 0,
            Maximum = 500,
            DecimalPlaces = 1,
            Increment = 0.5m,
            Value = 75
        };
        var lblTempHint = new Label
        {
            Text = "超过此值触发高温报警",
            Location = new Point(310, 40),
            Size = new Size(200, 28),
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Color.Gray
        };

        var lblPressureLow = new Label
        {
            Text = "压力下限 (MPa):",
            Location = new Point(20, 80),
            Size = new Size(160, 28),
            TextAlign = ContentAlignment.MiddleRight
        };
        _nudPressureLow = new NumericUpDown
        {
            Location = new Point(195, 80),
            Size = new Size(100, 28),
            Minimum = 0,
            Maximum = 100,
            DecimalPlaces = 2,
            Increment = 0.05m,
            Value = 0.1m
        };
        var lblPressureHint = new Label
        {
            Text = "低于此值触发低压报警",
            Location = new Point(310, 80),
            Size = new Size(200, 28),
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Color.Gray
        };

        grpAlarm.Controls.AddRange(new Control[]
        {
            lblTempHigh, _nudTemperatureHigh, lblTempHint,
            lblPressureLow, _nudPressureLow, lblPressureHint
        });

        _tabAlarm.Controls.Add(grpAlarm);
    }

    private void BuildSystemTab()
    {
        var grpSystem = new GroupBox
        {
            Text = "系统运行参数",
            Location = new Point(15, 15),
            Size = new Size(610, 180),
            Font = new Font(this.Font.FontFamily, 9.5f)
        };

        var lblRefresh = new Label
        {
            Text = "数据刷新间隔 (ms):",
            Location = new Point(20, 40),
            Size = new Size(160, 28),
            TextAlign = ContentAlignment.MiddleRight
        };
        _nudRefreshInterval = new NumericUpDown
        {
            Location = new Point(195, 40),
            Size = new Size(100, 28),
            Minimum = 100,
            Maximum = 10000,
            Increment = 100,
            Value = 500
        };
        var lblRefreshHint = new Label
        {
            Text = "推荐值: 500 - 2000ms",
            Location = new Point(310, 40),
            Size = new Size(200, 28),
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Color.Gray
        };

        var lblRetention = new Label
        {
            Text = "数据保留天数:",
            Location = new Point(20, 80),
            Size = new Size(160, 28),
            TextAlign = ContentAlignment.MiddleRight
        };
        _nudRetentionDays = new NumericUpDown
        {
            Location = new Point(195, 80),
            Size = new Size(100, 28),
            Minimum = 1,
            Maximum = 3650,
            Increment = 7,
            Value = 90
        };
        var lblRetentionHint = new Label
        {
            Text = "超过此天数的数据将自动清理",
            Location = new Point(310, 80),
            Size = new Size(250, 28),
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Color.Gray
        };

        grpSystem.Controls.AddRange(new Control[]
        {
            lblRefresh, _nudRefreshInterval, lblRefreshHint,
            lblRetention, _nudRetentionDays, lblRetentionHint
        });

        _tabSystem.Controls.Add(grpSystem);
    }

    private void BuildLanguageTab()
    {
        var grpLanguage = new GroupBox
        {
            Text = "界面语言",
            Location = new Point(15, 15),
            Size = new Size(610, 120),
            Font = new Font(this.Font.FontFamily, 9.5f)
        };

        var lblLang = new Label
        {
            Text = "选择语言:",
            Location = new Point(20, 40),
            Size = new Size(160, 28),
            TextAlign = ContentAlignment.MiddleRight
        };
        _cmbLanguage = new ComboBox
        {
            Location = new Point(195, 40),
            Size = new Size(160, 28),
            DropDownStyle = ComboBoxStyle.DropDownList
        };
        _cmbLanguage.Items.AddRange(new object[] { "中文", "English" });
        _cmbLanguage.SelectedIndex = 0;

        var lblLangHint = new Label
        {
            Text = "更改语言后需重启软件生效",
            Location = new Point(370, 40),
            Size = new Size(220, 28),
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Color.Gray
        };

        grpLanguage.Controls.AddRange(new Control[] { lblLang, _cmbLanguage, lblLangHint });

        _tabLanguage.Controls.Add(grpLanguage);
    }

    private void LoadConfiguration()
    {
        try
        {
            // Bind configuration to AppConfig model
            _appConfig = new AppConfig();
            _configuration.Bind(_appConfig);

            // Load Communication settings
            _cmbDriver.SelectedItem = _appConfig.Communication.Driver;
            OnDriverChanged(null, EventArgs.Empty);

            if (_appConfig.Communication.ModbusTcp != null)
            {
                _txtModbusIp.Text = _appConfig.Communication.ModbusTcp.Ip;
                _nudModbusPort.Value = Math.Clamp(_appConfig.Communication.ModbusTcp.Port,
                    _nudModbusPort.Minimum, _nudModbusPort.Maximum);
                _nudModbusStation.Value = Math.Clamp(_appConfig.Communication.ModbusTcp.StationId,
                    _nudModbusStation.Minimum, _nudModbusStation.Maximum);
            }

            if (_appConfig.Communication.SiemensS7 != null)
            {
                _txtSiemensIp.Text = _appConfig.Communication.SiemensS7.Ip;
                _nudSiemensRack.Value = Math.Clamp(_appConfig.Communication.SiemensS7.Rack,
                    _nudSiemensRack.Minimum, _nudSiemensRack.Maximum);
                _nudSiemensSlot.Value = Math.Clamp(_appConfig.Communication.SiemensS7.Slot,
                    _nudSiemensSlot.Minimum, _nudSiemensSlot.Maximum);
            }

            if (_appConfig.Communication.MitsubishiFx != null)
            {
                _cmbFxPortName.SelectedItem = _appConfig.Communication.MitsubishiFx.PortName;
                _cmbFxBaudRate.SelectedItem = _appConfig.Communication.MitsubishiFx.BaudRate.ToString();
            }

            // Load Alarm settings
            _nudTemperatureHigh.Value = Math.Clamp((decimal)_appConfig.Alarm.TemperatureHigh,
                _nudTemperatureHigh.Minimum, _nudTemperatureHigh.Maximum);
            _nudPressureLow.Value = Math.Clamp((decimal)_appConfig.Alarm.PressureLow,
                _nudPressureLow.Minimum, _nudPressureLow.Maximum);

            // Load System settings
            _nudRefreshInterval.Value = Math.Clamp(_appConfig.UI.RefreshIntervalMs,
                _nudRefreshInterval.Minimum, _nudRefreshInterval.Maximum);
            _nudRetentionDays.Value = Math.Clamp(_appConfig.Database.RetentionDays,
                _nudRetentionDays.Minimum, _nudRetentionDays.Maximum);

            // Load Language
            _cmbLanguage.SelectedItem = _appConfig.UI.Language == "en-US" ? "English" : "中文";

            _lblStatus.Text = "配置已加载";
        }
        catch (Exception ex)
        {
            _lblStatus.Text = "配置加载失败";
            MessageBox.Show($"加载配置失败:\n{ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async Task SaveConfigurationAsync()
    {
        try
        {
            _lblStatus.Text = "正在保存配置...";
            _btnSave.Enabled = false;

            // Update AppConfig from UI values
            _appConfig.Communication.Driver = _cmbDriver.SelectedItem?.ToString() ?? "Simulated";

            _appConfig.Communication.ModbusTcp ??= new ModbusTcpConfig();
            _appConfig.Communication.ModbusTcp.Ip = _txtModbusIp.Text.Trim();
            _appConfig.Communication.ModbusTcp.Port = (int)_nudModbusPort.Value;
            _appConfig.Communication.ModbusTcp.StationId = (int)_nudModbusStation.Value;

            _appConfig.Communication.SiemensS7 ??= new SiemensS7Config();
            _appConfig.Communication.SiemensS7.Ip = _txtSiemensIp.Text.Trim();
            _appConfig.Communication.SiemensS7.Rack = (short)_nudSiemensRack.Value;
            _appConfig.Communication.SiemensS7.Slot = (short)_nudSiemensSlot.Value;

            _appConfig.Communication.MitsubishiFx ??= new MitsubishiFxConfig();
            _appConfig.Communication.MitsubishiFx.PortName = _cmbFxPortName.SelectedItem?.ToString() ?? "COM1";
            _appConfig.Communication.MitsubishiFx.BaudRate = int.TryParse(
                _cmbFxBaudRate.SelectedItem?.ToString(), out int baud) ? baud : 9600;

            _appConfig.Alarm.TemperatureHigh = (double)_nudTemperatureHigh.Value;
            _appConfig.Alarm.PressureLow = (double)_nudPressureLow.Value;

            _appConfig.UI.RefreshIntervalMs = (int)_nudRefreshInterval.Value;
            _appConfig.Database.RetentionDays = (int)_nudRetentionDays.Value;
            _appConfig.UI.Language = _cmbLanguage.SelectedItem?.ToString() == "English" ? "en-US" : "zh-CN";

            // Serialize to JSON and write to appsettings.json
            string filePath = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
            var jsonObject = new
            {
                Communication = new
                {
                    Driver = _appConfig.Communication.Driver,
                    ModbusTcp = new
                    {
                        _appConfig.Communication.ModbusTcp.Ip,
                        _appConfig.Communication.ModbusTcp.Port,
                        _appConfig.Communication.ModbusTcp.StationId
                    },
                    SiemensS7 = new
                    {
                        _appConfig.Communication.SiemensS7.Ip,
                        _appConfig.Communication.SiemensS7.Rack,
                        _appConfig.Communication.SiemensS7.Slot
                    },
                    MitsubishiFx = new
                    {
                        _appConfig.Communication.MitsubishiFx.PortName,
                        _appConfig.Communication.MitsubishiFx.BaudRate
                    }
                },
                Database = new
                {
                    RetentionDays = _appConfig.Database.RetentionDays,
                    BackupTime = _appConfig.Database.BackupTime
                },
                Alarm = new
                {
                    TemperatureHigh = _appConfig.Alarm.TemperatureHigh,
                    PressureLow = _appConfig.Alarm.PressureLow
                },
                UI = new
                {
                    RefreshIntervalMs = _appConfig.UI.RefreshIntervalMs,
                    Language = _appConfig.UI.Language
                }
            };

            var jsonOptions = new JsonSerializerOptions
            {
                WriteIndented = true,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            };

            string jsonString = JsonSerializer.Serialize(jsonObject, jsonOptions);

            await Task.Run(() => File.WriteAllText(filePath, jsonString));

            _lblStatus.Text = "配置已保存 — 部分设置需重启后生效";
            MessageBox.Show(
                "配置保存成功。\n\n通信设置和语言更改需要重启软件后生效。",
                "保存成功",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            _lblStatus.Text = "保存失败";
            MessageBox.Show($"保存配置失败:\n{ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            _btnSave.Enabled = true;
        }
    }
}
