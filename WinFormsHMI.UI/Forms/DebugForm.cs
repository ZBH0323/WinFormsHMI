// 本项目为独立开发，参考了 PLC-CommunTools、HslCommunication 等开源项目的架构思想

using System.Text;
using WinFormsHMI.Communication;
using WinFormsHMI.Core.Interfaces;
using WinFormsHMI.Core.Models;

namespace WinFormsHMI.UI.Forms;

public partial class DebugForm : Form
{
    private readonly CommunicationManager _commManager;

    private Panel _topPanel;
    private Label _lblDriver;
    private ComboBox _cmbDriver;
    private Button _btnConnect, _btnDisconnect;
    private Label _lblDeviceInfo;

    private GroupBox _grpRead, _grpWrite;
    private Label _lblReadAddress, _lblReadLength, _lblReadResult;
    private TextBox _txtReadAddress, _txtReadResult;
    private NumericUpDown _nudReadLength;
    private Button _btnRead;

    private Label _lblWriteAddress, _lblWriteValue;
    private TextBox _txtWriteAddress, _txtWriteValue;
    private Button _btnWrite;

    private RichTextBox _rtbLog;

    private Panel _statusPanel;
    private Label _lblConnectionStatus, _lblSuccessRate, _lblAvgResponseTime;
    private Label _lblConnectionStatusVal, _lblSuccessRateVal, _lblAvgResponseTimeVal;

    private System.Windows.Forms.Timer _statsTimer;

    public DebugForm(CommunicationManager commManager)
    {
        _commManager = commManager;
        InitializeComponent();
        InitializeTimer();
    }

    private void InitializeComponent()
    {
        this.Text = "通信调试";
        this.Size = new Size(1100, 750);
        this.MinimumSize = new Size(800, 550);
        this.StartPosition = FormStartPosition.CenterScreen;
        this.SetStyle(ControlStyles.DoubleBuffer | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint, true);
        this.DoubleBuffered = true;

        // ===== Top Panel (driver selection + connect/disconnect) =====
        _topPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 56,
            Padding = new Padding(10, 8, 10, 8),
            BackColor = Color.FromArgb(245, 245, 245)
        };

        _lblDriver = new Label
        {
            Text = "驱动类型:",
            Location = new Point(12, 16),
            Size = new Size(65, 25),
            TextAlign = ContentAlignment.MiddleRight
        };

        _cmbDriver = new ComboBox
        {
            Location = new Point(82, 14),
            Size = new Size(140, 28),
            DropDownStyle = ComboBoxStyle.DropDownList,
            DropDownHeight = 120
        };
        _cmbDriver.Items.AddRange(new object[] { "Simulated", "ModbusTcp", "SiemensS7", "MitsubishiFx" });
        _cmbDriver.SelectedIndex = 0;
        _cmbDriver.SelectedIndexChanged += async (s, e) => await SwitchDriverAsync();

        _btnConnect = new Button
        {
            Text = "连接",
            Location = new Point(240, 10),
            Size = new Size(80, 36),
            BackColor = Color.ForestGreen,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font(this.Font.FontFamily, 9.5f, FontStyle.Bold),
            UseVisualStyleBackColor = false,
            Cursor = Cursors.Hand
        };
        _btnConnect.FlatAppearance.BorderSize = 0;
        _btnConnect.Click += async (s, e) => await ConnectAsync();

        _btnDisconnect = new Button
        {
            Text = "断开",
            Location = new Point(330, 10),
            Size = new Size(80, 36),
            BackColor = Color.Firebrick,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font(this.Font.FontFamily, 9.5f, FontStyle.Bold),
            UseVisualStyleBackColor = false,
            Cursor = Cursors.Hand,
            Enabled = false
        };
        _btnDisconnect.FlatAppearance.BorderSize = 0;
        _btnDisconnect.Click += async (s, e) => await DisconnectAsync();

        _lblDeviceInfo = new Label
        {
            Location = new Point(430, 12),
            Size = new Size(630, 30),
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font(this.Font.FontFamily, 9f),
            ForeColor = Color.FromArgb(80, 80, 80),
            Text = "设备: 未连接"
        };

        _topPanel.Controls.AddRange(new Control[]
        {
            _lblDriver, _cmbDriver, _btnConnect, _btnDisconnect, _lblDeviceInfo
        });

        // ===== Read GroupBox =====
        _grpRead = new GroupBox
        {
            Text = "读取操作",
            Location = new Point(12, 68),
            Size = new Size(530, 160),
            Font = new Font(this.Font.FontFamily, 9.5f)
        };

        _lblReadAddress = new Label
        {
            Text = "地址:",
            Location = new Point(18, 30),
            Size = new Size(45, 28),
            TextAlign = ContentAlignment.MiddleRight
        };
        _txtReadAddress = new TextBox
        {
            Location = new Point(70, 30),
            Size = new Size(140, 28),
            Text = "40001",
            Font = new Font("Consolas", 10f)
        };

        _lblReadLength = new Label
        {
            Text = "长度:",
            Location = new Point(225, 30),
            Size = new Size(45, 28),
            TextAlign = ContentAlignment.MiddleRight
        };
        _nudReadLength = new NumericUpDown
        {
            Location = new Point(275, 30),
            Size = new Size(70, 28),
            Minimum = 1,
            Maximum = 256,
            Value = 4
        };

        _btnRead = new Button
        {
            Text = "读取",
            Location = new Point(360, 28),
            Size = new Size(80, 32),
            BackColor = Color.SteelBlue,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font(this.Font.FontFamily, 9.5f, FontStyle.Bold),
            UseVisualStyleBackColor = false,
            Cursor = Cursors.Hand
        };
        _btnRead.FlatAppearance.BorderSize = 0;
        _btnRead.Click += async (s, e) => await ReadAsync();

        _lblReadResult = new Label
        {
            Text = "读取结果:",
            Location = new Point(18, 72),
            Size = new Size(65, 25),
            TextAlign = ContentAlignment.MiddleRight
        };
        _txtReadResult = new TextBox
        {
            Location = new Point(18, 100),
            Size = new Size(490, 48),
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            Font = new Font("Consolas", 9.5f),
            BackColor = Color.FromArgb(250, 250, 250),
            BorderStyle = BorderStyle.FixedSingle
        };

        _grpRead.Controls.AddRange(new Control[]
        {
            _lblReadAddress, _txtReadAddress, _lblReadLength, _nudReadLength,
            _btnRead, _lblReadResult, _txtReadResult
        });

        // ===== Write GroupBox =====
        _grpWrite = new GroupBox
        {
            Text = "写入操作",
            Location = new Point(554, 68),
            Size = new Size(520, 160),
            Font = new Font(this.Font.FontFamily, 9.5f)
        };

        _lblWriteAddress = new Label
        {
            Text = "地址:",
            Location = new Point(18, 30),
            Size = new Size(45, 28),
            TextAlign = ContentAlignment.MiddleRight
        };
        _txtWriteAddress = new TextBox
        {
            Location = new Point(70, 30),
            Size = new Size(140, 28),
            Text = "40001",
            Font = new Font("Consolas", 10f)
        };

        _lblWriteValue = new Label
        {
            Text = "值(Hex):",
            Location = new Point(225, 30),
            Size = new Size(65, 28),
            TextAlign = ContentAlignment.MiddleRight
        };
        _txtWriteValue = new TextBox
        {
            Location = new Point(295, 30),
            Size = new Size(130, 28),
            Text = "FF 00 00 00",
            Font = new Font("Consolas", 10f)
        };

        _btnWrite = new Button
        {
            Text = "写入",
            Location = new Point(435, 28),
            Size = new Size(72, 32),
            BackColor = Color.DarkOrange,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font(this.Font.FontFamily, 9.5f, FontStyle.Bold),
            UseVisualStyleBackColor = false,
            Cursor = Cursors.Hand
        };
        _btnWrite.FlatAppearance.BorderSize = 0;
        _btnWrite.Click += async (s, e) => await WriteAsync();

        var lblWriteHint = new Label
        {
            Text = "格式: FF 00 AA (空格分隔的十六进制字节)",
            Location = new Point(18, 72),
            Size = new Size(480, 25),
            ForeColor = Color.Gray,
            Font = new Font(this.Font.FontFamily, 8.5f)
        };

        var lblWriteNote = new Label
        {
            Text = "提示: 写入操作会直接影响设备寄存器，请谨慎操作",
            Location = new Point(18, 100),
            Size = new Size(480, 25),
            ForeColor = Color.OrangeRed,
            Font = new Font(this.Font.FontFamily, 8.5f)
        };

        _grpWrite.Controls.AddRange(new Control[]
        {
            _lblWriteAddress, _txtWriteAddress, _lblWriteValue, _txtWriteValue,
            _btnWrite, lblWriteHint, lblWriteNote
        });

        // ===== Communication Log RichTextBox =====
        _rtbLog = new RichTextBox
        {
            Location = new Point(12, 238),
            Size = new Size(1060, 370),
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
            ReadOnly = true,
            BackColor = Color.FromArgb(30, 30, 30),
            ForeColor = Color.FromArgb(180, 230, 180),
            Font = new Font("Consolas", 9.5f),
            BorderStyle = BorderStyle.FixedSingle,
            WordWrap = true,
            DetectUrls = false
        };

        // ===== Status Panel (bottom) =====
        _statusPanel = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 40,
            BackColor = Color.FromArgb(245, 245, 245),
            Padding = new Padding(12, 4, 12, 4)
        };

        _lblConnectionStatus = new Label
        {
            Text = "连接状态:",
            Location = new Point(12, 10),
            Size = new Size(70, 22),
            Font = new Font(this.Font.FontFamily, 9f, FontStyle.Bold)
        };
        _lblConnectionStatusVal = new Label
        {
            Text = "未连接",
            Location = new Point(82, 10),
            Size = new Size(80, 22),
            ForeColor = Color.Red,
            Font = new Font(this.Font.FontFamily, 9f, FontStyle.Bold)
        };

        _lblSuccessRate = new Label
        {
            Text = "成功率:",
            Location = new Point(200, 10),
            Size = new Size(55, 22),
            Font = new Font(this.Font.FontFamily, 9f)
        };
        _lblSuccessRateVal = new Label
        {
            Text = "-- %",
            Location = new Point(255, 10),
            Size = new Size(80, 22),
            ForeColor = Color.Gray,
            Font = new Font(this.Font.FontFamily, 9f, FontStyle.Bold)
        };

        _lblAvgResponseTime = new Label
        {
            Text = "平均响应时间:",
            Location = new Point(370, 10),
            Size = new Size(100, 22),
            Font = new Font(this.Font.FontFamily, 9f)
        };
        _lblAvgResponseTimeVal = new Label
        {
            Text = "-- ms",
            Location = new Point(475, 10),
            Size = new Size(80, 22),
            ForeColor = Color.Gray,
            Font = new Font(this.Font.FontFamily, 9f, FontStyle.Bold)
        };

        _statusPanel.Controls.AddRange(new Control[]
        {
            _lblConnectionStatus, _lblConnectionStatusVal,
            _lblSuccessRate, _lblSuccessRateVal,
            _lblAvgResponseTime, _lblAvgResponseTimeVal
        });

        // Add all controls to form
        this.Controls.AddRange(new Control[]
        {
            _topPanel, _grpRead, _grpWrite, _rtbLog, _statusPanel
        });

        // Subscribe to connection events
        _commManager.ConnectionChanged += OnConnectionChanged;
        _commManager.DataReceived += OnDataReceived;
        this.Disposed += (s, e) =>
        {
            _commManager.ConnectionChanged -= OnConnectionChanged;
            _commManager.DataReceived -= OnDataReceived;
            _statsTimer?.Stop();
            _statsTimer?.Dispose();
        };

        // Load current driver from configuration
        if (_commManager.CurrentConfig != null)
        {
            int idx = _cmbDriver.FindStringExact(_commManager.CurrentConfig.Driver);
            if (idx >= 0) _cmbDriver.SelectedIndex = idx;
        }
    }

    private void InitializeTimer()
    {
        _statsTimer = new System.Windows.Forms.Timer { Interval = 1000 };
        _statsTimer.Tick += (s, e) => UpdateStatsDisplay();
        _statsTimer.Start();
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        UpdateStatsDisplay();
        AppendLog("=== 通信调试窗口已启动 ===");
        AppendLog($"当前驱动: {_cmbDriver.SelectedItem ?? "N/A"}");
        AppendLog($"连接状态: {(_commManager.CurrentDevice?.IsConnected == true ? "已连接" : "未连接")}");
    }

    private void AppendLog(string message)
    {
        if (this.InvokeRequired)
        {
            this.Invoke(() => AppendLog(message));
            return;
        }

        string timestamp = DateTime.Now.ToString("HH:mm:ss.fff");
        string line = $"[{timestamp}] {message}";

        _rtbLog.AppendText(line + Environment.NewLine);
        _rtbLog.ScrollToCaret();

        // Limit log lines to prevent memory issues (keep ~5000 lines)
        if (_rtbLog.Lines.Length > 5000)
        {
            int excessLines = _rtbLog.Lines.Length - 5000;
            int charsToRemove = 0;
            for (int i = 0; i < excessLines; i++)
            {
                charsToRemove += _rtbLog.Lines[i].Length + Environment.NewLine.Length;
            }
            _rtbLog.Select(0, charsToRemove);
            _rtbLog.SelectedText = "";
        }
    }

    private void UpdateStatsDisplay()
    {
        if (this.InvokeRequired)
        {
            this.Invoke(UpdateStatsDisplay);
            return;
        }

        bool isConnected = _commManager.CurrentDevice?.IsConnected == true;
        var stats = _commManager.Stats;

        // Connection status
        _lblConnectionStatusVal.Text = isConnected ? "已连接" : "未连接";
        _lblConnectionStatusVal.ForeColor = isConnected ? Color.Green : Color.Red;

        _btnConnect.Enabled = !isConnected;
        _btnDisconnect.Enabled = isConnected;

        // Device info
        if (isConnected && _commManager.CurrentDevice != null)
        {
            string driverName = _cmbDriver.SelectedItem?.ToString() ?? "Unknown";
            _lblDeviceInfo.Text = $"设备: {driverName} | 已连接";
        }
        else
        {
            _lblDeviceInfo.Text = "设备: 未连接";
        }

        // Stats
        _lblSuccessRateVal.Text = $"{stats.SuccessRate:F1} %";
        _lblSuccessRateVal.ForeColor = stats.SuccessRate >= 90 ? Color.Green
            : stats.SuccessRate >= 50 ? Color.Orange : Color.Red;

        _lblAvgResponseTimeVal.Text = $"{stats.AverageResponseTimeMs:F1} ms";
        _lblAvgResponseTimeVal.ForeColor = stats.AverageResponseTimeMs < 100 ? Color.Green
            : stats.AverageResponseTimeMs < 500 ? Color.Orange : Color.Red;
    }

    private async Task SwitchDriverAsync()
    {
        string driverName = _cmbDriver.SelectedItem?.ToString() ?? "Simulated";

        try
        {
            AppendLog($">>> 切换驱动到: {driverName}");
            await _commManager.SwitchDriverAsync(driverName);
            AppendLog($"<<< 驱动切换完成: {driverName}");
            UpdateStatsDisplay();
        }
        catch (Exception ex)
        {
            AppendLog($"!!! 驱动切换失败: {ex.Message}");
            MessageBox.Show($"切换驱动失败:\n{ex.Message}", "错误",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async Task ConnectAsync()
    {
        try
        {
            AppendLog(">>> 正在连接设备...");
            _btnConnect.Enabled = false;

            var result = await _commManager.ConnectAsync();

            if (result.IsSuccess)
            {
                AppendLog("<<< 设备连接成功");

                // Get device info
                var deviceInfo = await _commManager.GetDeviceInfoAsync();
                if (deviceInfo != null)
                {
                    _lblDeviceInfo.Text = $"设备: {deviceInfo.DeviceType} | {deviceInfo.FirmwareVersion}";
                    AppendLog($"设备信息: {deviceInfo.DeviceType}, FW: {deviceInfo.FirmwareVersion}");
                }
            }
            else
            {
                AppendLog($"!!! 连接失败: {result.Message}");
                MessageBox.Show($"连接失败:\n{result.Message}", "连接错误",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }

            UpdateStatsDisplay();
        }
        catch (Exception ex)
        {
            AppendLog($"!!! 连接异常: {ex.Message}");
            MessageBox.Show($"连接异常:\n{ex.Message}", "错误",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            _btnConnect.Enabled = _commManager.CurrentDevice?.IsConnected != true;
        }
    }

    private async Task DisconnectAsync()
    {
        try
        {
            AppendLog(">>> 正在断开连接...");
            _btnDisconnect.Enabled = false;

            var result = await _commManager.DisconnectAsync();

            if (result.IsSuccess)
            {
                AppendLog("<<< 设备已断开连接");
            }
            else
            {
                AppendLog($"!!! 断开失败: {result.Message}");
            }

            UpdateStatsDisplay();
        }
        catch (Exception ex)
        {
            AppendLog($"!!! 断开异常: {ex.Message}");
        }
        finally
        {
            _btnDisconnect.Enabled = _commManager.CurrentDevice?.IsConnected == true;
        }
    }

    private async Task ReadAsync()
    {
        string address = _txtReadAddress.Text.Trim();
        if (string.IsNullOrEmpty(address))
        {
            MessageBox.Show("请输入读取地址。", "输入错误", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        ushort length = (ushort)_nudReadLength.Value;

        try
        {
            AppendLog($">>> 读取: 地址={address}, 长度={length}");
            _btnRead.Enabled = false;
            _txtReadResult.Text = "读取中...";

            var result = await _commManager.ReadAsync(address, length);

            if (result.IsSuccess && result.Data != null)
            {
                // Format bytes as hex string
                string hex = BitConverter.ToString(result.Data).Replace("-", " ");
                _txtReadResult.Text = $"HEX: {hex}";

                // For short reads, also show decimal interpretation
                if (result.Data.Length <= 4)
                {
                    var sb = new StringBuilder();
                    sb.AppendLine($"HEX: {hex}");
                    sb.Append($"DEC: {string.Join(", ", result.Data)}");
                    _txtReadResult.Text = sb.ToString();
                }

                AppendLog($"<<< 读取成功 [{result.Data.Length} bytes]: {hex}");
            }
            else
            {
                _txtReadResult.Text = "读取失败";
                AppendLog($"!!! 读取失败: {result.Message}");
                MessageBox.Show($"读取失败:\n{result.Message}", "读取错误",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
        catch (Exception ex)
        {
            _txtReadResult.Text = "读取异常";
            AppendLog($"!!! 读取异常: {ex.Message}");
            MessageBox.Show($"读取异常:\n{ex.Message}", "错误",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            _btnRead.Enabled = true;
        }
    }

    private async Task WriteAsync()
    {
        string address = _txtWriteAddress.Text.Trim();
        string valueText = _txtWriteValue.Text.Trim();

        if (string.IsNullOrEmpty(address))
        {
            MessageBox.Show("请输入写入地址。", "输入错误", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (string.IsNullOrEmpty(valueText))
        {
            MessageBox.Show("请输入写入值。", "输入错误", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        // Parse hex string to byte array
        byte[]? data = ParseHexString(valueText);
        if (data == null)
        {
            MessageBox.Show(
                "写入值格式无效。\n请使用十六进制格式，如: FF 00 AA",
                "格式错误",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        var confirmResult = MessageBox.Show(
            $"确认写入?\n\n地址: {address}\n数据: {BitConverter.ToString(data).Replace("-", " ")}\n字节数: {data.Length}\n\n此操作不可撤销，请确认！",
            "确认写入",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning);

        if (confirmResult != DialogResult.Yes)
            return;

        try
        {
            AppendLog($">>> 写入: 地址={address}, 数据={BitConverter.ToString(data).Replace("-", " ")}");
            _btnWrite.Enabled = false;

            var result = await _commManager.WriteAsync(address, data);

            if (result.IsSuccess)
            {
                AppendLog("<<< 写入成功");
                MessageBox.Show("写入成功。", "成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                AppendLog($"!!! 写入失败: {result.Message}");
                MessageBox.Show($"写入失败:\n{result.Message}", "写入错误",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
        catch (Exception ex)
        {
            AppendLog($"!!! 写入异常: {ex.Message}");
            MessageBox.Show($"写入异常:\n{ex.Message}", "错误",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            _btnWrite.Enabled = true;
        }
    }

    private static byte[]? ParseHexString(string hex)
    {
        try
        {
            // Remove all spaces, hyphens, commas
            string cleaned = hex.Replace(" ", "").Replace("-", "").Replace(",", "");

            if (cleaned.Length % 2 != 0)
                return null;

            byte[] result = new byte[cleaned.Length / 2];
            for (int i = 0; i < result.Length; i++)
            {
                result[i] = Convert.ToByte(cleaned.Substring(i * 2, 2), 16);
            }
            return result;
        }
        catch
        {
            return null;
        }
    }

    private void OnConnectionChanged(object? sender, ConnectionChangedEventArgs e)
    {
        if (this.InvokeRequired)
        {
            this.Invoke(() => OnConnectionChanged(sender, e));
            return;
        }

        string state = e.IsConnected ? "已连接" : "已断开";
        AppendLog($"--- 连接状态变更: {state} at {e.Timestamp:HH:mm:ss} ---");
        UpdateStatsDisplay();
    }

    private void OnDataReceived(object? sender, DataReceivedEventArgs e)
    {
        if (this.InvokeRequired)
        {
            this.Invoke(() => OnDataReceived(sender, e));
            return;
        }

        AppendLog($"<-- 数据接收: 地址={e.Address}, 值={e.Value?.ToString() ?? "null"}");
    }
}
