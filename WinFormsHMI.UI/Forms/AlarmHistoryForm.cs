// 本项目为独立开发，参考了 PLC-CommunTools、HslCommunication 等开源项目的架构思想

using System.Data;
using System.IO;
using OfficeOpenXml;
using WinFormsHMI.Core.Global;
using WinFormsHMI.Core.Interfaces;
using WinFormsHMI.Core.Models;

namespace WinFormsHMI.UI.Forms;

public partial class AlarmHistoryForm : Form
{
    private readonly IAlarmService _alarmService;

    private Panel _filterPanel;
    private Label _lblFrom, _lblTo, _lblLevel;
    private DateTimePicker _dtpFrom, _dtpTo;
    private ComboBox _cmbLevel;
    private CheckBox _chkUnackedOnly;
    private Button _btnQuery, _btnExport, _btnAcknowledge;
    private DataGridView _dgvAlarms;
    private StatusStrip _statusStrip;
    private ToolStripStatusLabel _lblStatus;

    public AlarmHistoryForm(IAlarmService alarmService)
    {
        _alarmService = alarmService;
        InitializeComponent();
    }

    private void InitializeComponent()
    {
        this.Text = "报警历史";
        this.Size = new Size(1200, 700);
        this.MinimumSize = new Size(900, 500);
        this.StartPosition = FormStartPosition.CenterScreen;
        this.SetStyle(ControlStyles.DoubleBuffer | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint, true);
        this.DoubleBuffered = true;

        // ===== Filter Panel (top) =====
        _filterPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 64,
            Padding = new Padding(10, 8, 10, 8),
            BackColor = Color.FromArgb(245, 245, 245)
        };

        _lblFrom = new Label
        {
            Text = "开始时间:",
            Location = new Point(12, 22),
            Size = new Size(65, 25),
            TextAlign = ContentAlignment.MiddleRight
        };

        _dtpFrom = new DateTimePicker
        {
            Location = new Point(82, 20),
            Size = new Size(150, 25),
            Format = DateTimePickerFormat.Custom,
            CustomFormat = "yyyy-MM-dd HH:mm"
        };
        _dtpFrom.Value = DateTime.Now.AddDays(-7);

        _lblTo = new Label
        {
            Text = "结束时间:",
            Location = new Point(242, 22),
            Size = new Size(65, 25),
            TextAlign = ContentAlignment.MiddleRight
        };

        _dtpTo = new DateTimePicker
        {
            Location = new Point(312, 20),
            Size = new Size(150, 25),
            Format = DateTimePickerFormat.Custom,
            CustomFormat = "yyyy-MM-dd HH:mm"
        };
        _dtpTo.Value = DateTime.Now;

        _lblLevel = new Label
        {
            Text = "报警级别:",
            Location = new Point(472, 22),
            Size = new Size(65, 25),
            TextAlign = ContentAlignment.MiddleRight
        };

        _cmbLevel = new ComboBox
        {
            Location = new Point(542, 20),
            Size = new Size(110, 25),
            DropDownStyle = ComboBoxStyle.DropDownList,
            DropDownHeight = 120
        };
        _cmbLevel.Items.AddRange(new object[] { "全部", "Emergency", "Important", "General" });
        _cmbLevel.SelectedIndex = 0;

        _chkUnackedOnly = new CheckBox
        {
            Text = "仅未确认",
            Location = new Point(662, 20),
            Size = new Size(90, 25)
        };

        _btnQuery = new Button
        {
            Text = "查询",
            Location = new Point(762, 16),
            Size = new Size(80, 36),
            BackColor = Color.SteelBlue,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font(this.Font.FontFamily, 9.5f, FontStyle.Bold),
            UseVisualStyleBackColor = false,
            Cursor = Cursors.Hand
        };
        _btnQuery.FlatAppearance.BorderSize = 0;
        _btnQuery.Click += async (s, e) => await LoadAlarmsAsync();

        _btnExport = new Button
        {
            Text = "导出Excel",
            Location = new Point(852, 16),
            Size = new Size(90, 36),
            FlatStyle = FlatStyle.Flat,
            Font = new Font(this.Font.FontFamily, 9.5f),
            UseVisualStyleBackColor = true,
            Cursor = Cursors.Hand
        };
        _btnExport.FlatAppearance.BorderSize = 0;
        _btnExport.Click += async (s, e) => await ExportToExcelAsync();

        _btnAcknowledge = new Button
        {
            Text = "确认报警",
            Location = new Point(952, 16),
            Size = new Size(90, 36),
            BackColor = Color.OrangeRed,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font(this.Font.FontFamily, 9.5f, FontStyle.Bold),
            UseVisualStyleBackColor = false,
            Cursor = Cursors.Hand
        };
        _btnAcknowledge.FlatAppearance.BorderSize = 0;
        _btnAcknowledge.Click += async (s, e) => await AcknowledgeAlarmAsync();

        _filterPanel.Controls.AddRange(new Control[]
        {
            _lblFrom, _dtpFrom, _lblTo, _dtpTo, _lblLevel, _cmbLevel,
            _chkUnackedOnly, _btnQuery, _btnExport, _btnAcknowledge
        });

        // ===== DataGridView (center) =====
        _dgvAlarms = new DataGridView
        {
            Dock = DockStyle.Fill,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            ReadOnly = true,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.None,
            ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Color.FromArgb(70, 130, 180),
                ForeColor = Color.White,
                Font = new Font(this.Font.FontFamily, 9.5f, FontStyle.Bold),
                Alignment = DataGridViewContentAlignment.MiddleCenter
            },
            DefaultCellStyle = new DataGridViewCellStyle
            {
                Font = new Font(this.Font.FontFamily, 9f),
                ForeColor = Color.FromArgb(50, 50, 50),
                SelectionBackColor = Color.FromArgb(200, 220, 240),
                SelectionForeColor = Color.Black
            },
            RowTemplate = { Height = 40 },
            CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
            GridColor = Color.FromArgb(230, 230, 230),
            EnableHeadersVisualStyles = false,
            RowHeadersVisible = false
        };

        _dgvAlarms.Columns.AddRange(new DataGridViewColumn[]
        {
            new DataGridViewTextBoxColumn
            {
                Name = "Id", HeaderText = "ID", Width = 45, FillWeight = 4,
                DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleCenter }
            },
            new DataGridViewTextBoxColumn
            {
                Name = "AlarmCode", HeaderText = "报警代码", Width = 85, FillWeight = 9
            },
            new DataGridViewTextBoxColumn
            {
                Name = "Level", HeaderText = "级别", Width = 75, FillWeight = 8
            },
            new DataGridViewTextBoxColumn
            {
                Name = "Title", HeaderText = "标题", Width = 130, FillWeight = 14
            },
            new DataGridViewTextBoxColumn
            {
                Name = "Message", HeaderText = "报警消息", Width = 200, FillWeight = 20
            },
            new DataGridViewTextBoxColumn
            {
                Name = "DeviceName", HeaderText = "设备名称", Width = 100, FillWeight = 10
            },
            new DataGridViewTextBoxColumn
            {
                Name = "IsAcknowledged", HeaderText = "已确认", Width = 60, FillWeight = 6,
                DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleCenter }
            },
            new DataGridViewTextBoxColumn
            {
                Name = "AcknowledgedBy", HeaderText = "确认人", Width = 80, FillWeight = 9
            },
            new DataGridViewTextBoxColumn
            {
                Name = "AcknowledgedAt", HeaderText = "确认时间", Width = 140, FillWeight = 14
            },
            new DataGridViewTextBoxColumn
            {
                Name = "OccurredAt", HeaderText = "发生时间", Width = 140, FillWeight = 14
            }
        });

        // ===== Status Strip (bottom) =====
        _statusStrip = new StatusStrip
        {
            BackColor = Color.FromArgb(245, 245, 245),
            RenderMode = ToolStripRenderMode.Professional
        };
        _lblStatus = new ToolStripStatusLabel
        {
            Text = "就绪",
            ForeColor = Color.Gray,
            Font = new Font(this.Font.FontFamily, 9f)
        };
        _statusStrip.Items.Add(_lblStatus);

        // Add controls to form
        this.Controls.Add(_dgvAlarms);
        this.Controls.Add(_filterPanel);
        this.Controls.Add(_statusStrip);

        // Subscribe to real-time alarm events
        _alarmService.AlarmTriggered += OnAlarmTriggered;
        this.Disposed += (s, e) => _alarmService.AlarmTriggered -= OnAlarmTriggered;
    }

    protected override async void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        await LoadAlarmsAsync();
    }

    private async void OnAlarmTriggered(object? sender, AlarmTriggeredEventArgs e)
    {
        if (this.InvokeRequired)
        {
            this.Invoke(() => OnAlarmTriggered(sender, e));
            return;
        }

        var alarm = e.Alarm;
        _dgvAlarms.Rows.Insert(0,
            alarm.Id, alarm.AlarmCode, alarm.Level, alarm.Title, alarm.Message,
            alarm.DeviceName, alarm.IsAcknowledged ? "是" : "否",
            alarm.AcknowledgedBy ?? "-",
            alarm.AcknowledgedAt?.ToString("yyyy-MM-dd HH:mm:ss") ?? "-",
            alarm.OccurredAt.ToString("yyyy-MM-dd HH:mm:ss"));

        // Highlight the new row briefly
        if (_dgvAlarms.Rows.Count > 0)
        {
            _dgvAlarms.Rows[0].Selected = true;
            _dgvAlarms.Rows[0].DefaultCellStyle.BackColor = Color.FromArgb(255, 255, 200);
        }

        _lblStatus.Text = $"新报警: {alarm.AlarmCode} - {alarm.Title}";
    }

    private async Task LoadAlarmsAsync()
    {
        try
        {
            _lblStatus.Text = "正在加载报警数据...";
            _btnQuery.Enabled = false;

            string? level = _cmbLevel.SelectedIndex <= 0 ? null : _cmbLevel.SelectedItem?.ToString();
            bool? ack = _chkUnackedOnly.Checked ? false : null;

            var alarms = await _alarmService.GetAlarmsAsync(
                _dtpFrom.Value,
                _dtpTo.Value,
                level,
                ack);

            _dgvAlarms.Rows.Clear();
            if (alarms.Count == 0)
            {
                _lblStatus.Text = "查询完成 — 没有匹配的报警记录";
                return;
            }

            foreach (var alarm in alarms)
            {
                int rowIdx = _dgvAlarms.Rows.Add(
                    alarm.Id,
                    alarm.AlarmCode,
                    alarm.Level,
                    alarm.Title,
                    alarm.Message,
                    alarm.DeviceName,
                    alarm.IsAcknowledged ? "是" : "否",
                    alarm.AcknowledgedBy ?? "-",
                    alarm.AcknowledgedAt?.ToString("yyyy-MM-dd HH:mm:ss") ?? "-",
                    alarm.OccurredAt.ToString("yyyy-MM-dd HH:mm:ss"));

                // Color-code by level
                if (alarm.Level == "Emergency")
                {
                    _dgvAlarms.Rows[rowIdx].DefaultCellStyle.BackColor = Color.FromArgb(255, 230, 230);
                }
                else if (alarm.Level == "Important")
                {
                    _dgvAlarms.Rows[rowIdx].DefaultCellStyle.BackColor = Color.FromArgb(255, 248, 220);
                }
            }

            _lblStatus.Text = $"查询完成 — 共 {alarms.Count} 条记录";
        }
        catch (Exception ex)
        {
            _lblStatus.Text = "加载失败";
            MessageBox.Show(
                $"加载报警数据失败:\n{ex.Message}",
                "错误",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
        finally
        {
            _btnQuery.Enabled = true;
        }
    }

    private async Task ExportToExcelAsync()
    {
        using var sfd = new SaveFileDialog
        {
            Filter = "Excel文件 (*.xlsx)|*.xlsx",
            DefaultExt = "xlsx",
            FileName = $"报警记录导出_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx",
            Title = "导出报警记录"
        };

        if (sfd.ShowDialog() != DialogResult.OK)
            return;

        try
        {
            _lblStatus.Text = "正在导出...";
            _btnExport.Enabled = false;

            // Export using EPPlus for full formatting control
            await Task.Run(() =>
            {
                ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

                using var package = new ExcelPackage(new FileInfo(sfd.FileName));
                var ws = package.Workbook.Worksheets.Add("报警记录");

                // Header row
                string[] headers = { "ID", "报警代码", "级别", "标题", "报警消息", "设备名称", "已确认", "确认人", "确认时间", "发生时间" };
                for (int i = 0; i < headers.Length; i++)
                {
                    var cell = ws.Cells[1, i + 1];
                    cell.Value = headers[i];
                    cell.Style.Font.Bold = true;
                    cell.Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                    cell.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.FromArgb(70, 130, 180));
                    cell.Style.Font.Color.SetColor(System.Drawing.Color.White);
                    cell.Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
                }

                // Data rows
                for (int r = 0; r < _dgvAlarms.Rows.Count; r++)
                {
                    for (int c = 0; c < _dgvAlarms.Columns.Count; c++)
                    {
                        var val = _dgvAlarms.Rows[r].Cells[c].Value;
                        ws.Cells[r + 2, c + 1].Value = val?.ToString() ?? "";
                    }
                }

                // Auto-fit columns
                ws.Cells[ws.Dimension.Address].AutoFitColumns();

                package.Save();
            });

            _lblStatus.Text = $"导出成功 — 文件: {Path.GetFileName(sfd.FileName)}";
            MessageBox.Show("报警记录导出成功。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            _lblStatus.Text = "导出失败";
            MessageBox.Show($"导出失败:\n{ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            _btnExport.Enabled = true;
        }
    }

    private async Task AcknowledgeAlarmAsync()
    {
        if (_dgvAlarms.SelectedRows.Count == 0)
        {
            MessageBox.Show(
                "请先选择一条需要确认的报警记录。",
                "提示",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return;
        }

        var row = _dgvAlarms.SelectedRows[0];
        if (row.Cells["IsAcknowledged"].Value?.ToString() == "是")
        {
            MessageBox.Show(
                "该报警已经确认过了。",
                "提示",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return;
        }

        int alarmId = Convert.ToInt32(row.Cells["Id"].Value);
        string username = GlobalVariables.CurrentUsername ?? "admin";

        var dialogResult = MessageBox.Show(
            $"确认将报警 ID={alarmId} 标记为已确认?\n\n确认人: {username}",
            "确认报警",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (dialogResult != DialogResult.Yes)
            return;

        try
        {
            _lblStatus.Text = "正在确认报警...";
            _btnAcknowledge.Enabled = false;

            await _alarmService.AcknowledgeAlarmAsync(alarmId, username);

            _lblStatus.Text = $"报警 ID={alarmId} 已确认";
            MessageBox.Show("报警确认成功。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);

            await LoadAlarmsAsync();
        }
        catch (Exception ex)
        {
            _lblStatus.Text = "确认失败";
            MessageBox.Show(
                $"报警确认失败:\n{ex.Message}",
                "错误",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
        finally
        {
            _btnAcknowledge.Enabled = true;
        }
    }
}
