// 本项目为独立开发，参考了 PLC-CommunTools、HslCommunication 等开源项目的架构思想

using System.IO;
using OfficeOpenXml;
using WinFormsHMI.Core.Interfaces;
using WinFormsHMI.Core.Models;

namespace WinFormsHMI.UI.Forms;

public partial class DataQueryForm : Form
{
    private readonly IProductionService _productionService;

    private Panel _filterPanel;
    private Label _lblFrom, _lblTo, _lblDataType;
    private DateTimePicker _dtpFrom, _dtpTo;
    private ComboBox _cmbDataType;
    private Button _btnQuery, _btnExport;

    private TabControl _tabControl;
    private TabPage _tabTable;
    private TabPage _tabSummary;

    private DataGridView _dgvData;

    // Summary labels
    private Label _lblTotalProd, _lblTotalGood, _lblTotalBad, _lblAvgRate;
    private Label _lblTotalProdVal, _lblTotalGoodVal, _lblTotalBadVal, _lblAvgRateVal;

    private StatusStrip _statusStrip;
    private ToolStripStatusLabel _lblStatus;

    private List<ProductionReport> _currentReports = new();

    public DataQueryForm(IProductionService productionService)
    {
        _productionService = productionService;
        InitializeComponent();
    }

    private void InitializeComponent()
    {
        this.Text = "生产数据查询";
        this.Size = new Size(1200, 720);
        this.MinimumSize = new Size(900, 550);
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
            Text = "开始日期:",
            Location = new Point(12, 22),
            Size = new Size(65, 25),
            TextAlign = ContentAlignment.MiddleRight
        };

        _dtpFrom = new DateTimePicker
        {
            Location = new Point(82, 20),
            Size = new Size(130, 25),
            Format = DateTimePickerFormat.Short
        };
        _dtpFrom.Value = DateTime.Now.AddDays(-7);

        _lblTo = new Label
        {
            Text = "结束日期:",
            Location = new Point(222, 22),
            Size = new Size(65, 25),
            TextAlign = ContentAlignment.MiddleRight
        };

        _dtpTo = new DateTimePicker
        {
            Location = new Point(292, 20),
            Size = new Size(130, 25),
            Format = DateTimePickerFormat.Short
        };
        _dtpTo.Value = DateTime.Now;

        _lblDataType = new Label
        {
            Text = "数据类型:",
            Location = new Point(432, 22),
            Size = new Size(65, 25),
            TextAlign = ContentAlignment.MiddleRight
        };

        _cmbDataType = new ComboBox
        {
            Location = new Point(502, 20),
            Size = new Size(110, 25),
            DropDownStyle = ComboBoxStyle.DropDownList
        };
        _cmbDataType.Items.AddRange(new object[] { "生产数量", "质量数据", "全部" });
        _cmbDataType.SelectedIndex = 0;

        _btnQuery = new Button
        {
            Text = "查询",
            Location = new Point(622, 16),
            Size = new Size(80, 36),
            BackColor = Color.SteelBlue,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font(this.Font.FontFamily, 9.5f, FontStyle.Bold),
            UseVisualStyleBackColor = false,
            Cursor = Cursors.Hand
        };
        _btnQuery.FlatAppearance.BorderSize = 0;
        _btnQuery.Click += async (s, e) => await QueryDataAsync();

        _btnExport = new Button
        {
            Text = "导出Excel",
            Location = new Point(712, 16),
            Size = new Size(90, 36),
            FlatStyle = FlatStyle.Flat,
            Font = new Font(this.Font.FontFamily, 9.5f),
            UseVisualStyleBackColor = true,
            Cursor = Cursors.Hand
        };
        _btnExport.FlatAppearance.BorderSize = 0;
        _btnExport.Click += async (s, e) => await ExportToExcelAsync();

        _filterPanel.Controls.AddRange(new Control[]
        {
            _lblFrom, _dtpFrom, _lblTo, _dtpTo, _lblDataType, _cmbDataType,
            _btnQuery, _btnExport
        });

        // ===== TabControl (center) =====
        _tabControl = new TabControl
        {
            Dock = DockStyle.Fill,
            Font = new Font(this.Font.FontFamily, 10f)
        };

        // --- Table Tab ---
        _tabTable = new TabPage("数据表");
        _tabTable.Padding = new Padding(6);

        _dgvData = new DataGridView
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

        _dgvData.Columns.AddRange(new DataGridViewColumn[]
        {
            new DataGridViewTextBoxColumn
            {
                Name = "Date", HeaderText = "日期", Width = 120, FillWeight = 12,
                DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleCenter }
            },
            new DataGridViewTextBoxColumn
            {
                Name = "ProductCount", HeaderText = "生产总数", Width = 100, FillWeight = 11,
                DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleRight }
            },
            new DataGridViewTextBoxColumn
            {
                Name = "GoodCount", HeaderText = "良品数", Width = 100, FillWeight = 11,
                DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleRight }
            },
            new DataGridViewTextBoxColumn
            {
                Name = "BadCount", HeaderText = "不良品数", Width = 100, FillWeight = 11,
                DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleRight }
            },
            new DataGridViewTextBoxColumn
            {
                Name = "AverageRate", HeaderText = "良品率 (%)", Width = 100, FillWeight = 10,
                DefaultCellStyle = new DataGridViewCellStyle
                {
                    Alignment = DataGridViewContentAlignment.MiddleRight,
                    Format = "F2"
                }
            },
            new DataGridViewTextBoxColumn
            {
                Name = "ProductionRate", HeaderText = "生产速率(件/时)", Width = 120, FillWeight = 12,
                DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleRight }
            }
        });

        _tabTable.Controls.Add(_dgvData);

        // --- Summary Tab ---
        _tabSummary = new TabPage("汇总");
        _tabSummary.Padding = new Padding(16);

        var summaryPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 5,
            BackColor = Color.White
        };
        summaryPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160));
        summaryPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        var summaryFont = new Font(this.Font.FontFamily, 14f, FontStyle.Bold);
        var valueFont = new Font(this.Font.FontFamily, 18f, FontStyle.Bold);

        _lblTotalProd = CreateSummaryLabel("生产总数:", summaryFont, ContentAlignment.MiddleRight);
        _lblTotalProdVal = CreateSummaryLabel("--", valueFont, ContentAlignment.MiddleLeft);
        _lblTotalProdVal.ForeColor = Color.SteelBlue;

        _lblTotalGood = CreateSummaryLabel("良品数:", summaryFont, ContentAlignment.MiddleRight);
        _lblTotalGoodVal = CreateSummaryLabel("--", valueFont, ContentAlignment.MiddleLeft);
        _lblTotalGoodVal.ForeColor = Color.ForestGreen;

        _lblTotalBad = CreateSummaryLabel("不良品数:", summaryFont, ContentAlignment.MiddleRight);
        _lblTotalBadVal = CreateSummaryLabel("--", valueFont, ContentAlignment.MiddleLeft);
        _lblTotalBadVal.ForeColor = Color.Firebrick;

        _lblAvgRate = CreateSummaryLabel("良品率:", summaryFont, ContentAlignment.MiddleRight);
        _lblAvgRateVal = CreateSummaryLabel("-- %", valueFont, ContentAlignment.MiddleLeft);
        _lblAvgRateVal.ForeColor = Color.DarkOrange;

        summaryPanel.Controls.Add(_lblTotalProd, 0, 0);
        summaryPanel.Controls.Add(_lblTotalProdVal, 1, 0);
        summaryPanel.Controls.Add(_lblTotalGood, 0, 1);
        summaryPanel.Controls.Add(_lblTotalGoodVal, 1, 1);
        summaryPanel.Controls.Add(_lblTotalBad, 0, 2);
        summaryPanel.Controls.Add(_lblTotalBadVal, 1, 2);
        summaryPanel.Controls.Add(_lblAvgRate, 0, 3);
        summaryPanel.Controls.Add(_lblAvgRateVal, 1, 3);

        _tabSummary.Controls.Add(summaryPanel);

        _tabControl.TabPages.Add(_tabTable);
        _tabControl.TabPages.Add(_tabSummary);

        // ===== Status Strip (bottom) =====
        _statusStrip = new StatusStrip
        {
            BackColor = Color.FromArgb(245, 245, 245)
        };
        _lblStatus = new ToolStripStatusLabel
        {
            Text = "就绪",
            ForeColor = Color.Gray,
            Font = new Font(this.Font.FontFamily, 9f)
        };
        _statusStrip.Items.Add(_lblStatus);

        // Add controls to form
        this.Controls.Add(_tabControl);
        this.Controls.Add(_filterPanel);
        this.Controls.Add(_statusStrip);

        // Subscribe to production updates
        _productionService.ProductionUpdated += OnProductionUpdated;
        this.Disposed += (s, e) => _productionService.ProductionUpdated -= OnProductionUpdated;
    }

    private static Label CreateSummaryLabel(string text, Font font, ContentAlignment alignment)
    {
        return new Label
        {
            Text = text,
            Dock = DockStyle.Fill,
            Font = font,
            TextAlign = alignment,
            Padding = new Padding(12, 0, 12, 0)
        };
    }

    protected override async void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        await QueryDataAsync();
    }

    private async void OnProductionUpdated(object? sender, DataUpdatedEventArgs e)
    {
        if (_dtpFrom.Value.Date <= DateTime.Today && _dtpTo.Value.Date >= DateTime.Today)
        {
            await QueryDataAsync();
        }
    }

    private async Task QueryDataAsync()
    {
        try
        {
            _lblStatus.Text = "正在查询生产数据...";
            _btnQuery.Enabled = false;

            DateTime fromDate = _dtpFrom.Value.Date;
            DateTime toDate = _dtpTo.Value.Date;

            if (fromDate > toDate)
            {
                MessageBox.Show("开始日期不能晚于结束日期。", "输入错误",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if ((toDate - fromDate).TotalDays > 90)
            {
                MessageBox.Show("日期范围不能超过90天。", "输入错误",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var results = new List<ProductionReport>();

            for (DateTime date = fromDate; date <= toDate; date = date.AddDays(1))
            {
                var report = await _productionService.GetDailyReportAsync(date);
                if (report != null)
                {
                    results.Add(report);
                }
                else
                {
                    results.Add(new ProductionReport { ReportDate = date });
                }
            }

            _currentReports = results;

            // Update summary
            int totalProd = results.Sum(r => r.TotalProductCount);
            int totalGood = results.Sum(r => r.TotalGoodCount);
            int totalBad = results.Sum(r => r.TotalBadCount);
            double avgRate = totalProd > 0 ? (double)totalGood / totalProd * 100 : 0;

            UpdateSummaryDisplay(totalProd, totalGood, totalBad, avgRate);
            UpdateTable(results);

            _lblStatus.Text = $"查询完成 -- {results.Count} 天数据";
        }
        catch (Exception ex)
        {
            _lblStatus.Text = "查询失败";
            MessageBox.Show(
                $"查询生产数据失败:\n{ex.Message}",
                "错误",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
        finally
        {
            _btnQuery.Enabled = true;
        }
    }

    private void UpdateSummaryDisplay(int totalProd, int totalGood, int totalBad, double avgRate)
    {
        _lblTotalProdVal.Text = totalProd.ToString("N0");
        _lblTotalGoodVal.Text = totalGood.ToString("N0");
        _lblTotalBadVal.Text = totalBad.ToString("N0");
        _lblAvgRateVal.Text = $"{avgRate:F1} %";
    }

    private void UpdateTable(List<ProductionReport> reports)
    {
        _dgvData.Rows.Clear();

        if (reports == null || reports.Count == 0)
            return;

        foreach (var report in reports)
        {
            double productionRate = 0;
            if (report.HourlyData != null && report.HourlyData.Count > 0)
            {
                productionRate = report.HourlyData.Average(h => h.ProductionRate);
            }

            _dgvData.Rows.Add(
                report.ReportDate.ToString("yyyy-MM-dd"),
                report.TotalProductCount,
                report.TotalGoodCount,
                report.TotalBadCount,
                report.AverageRate,
                productionRate);
        }
    }

    private async Task ExportToExcelAsync()
    {
        if (_currentReports == null || _currentReports.Count == 0)
        {
            MessageBox.Show("没有可导出的数据，请先执行查询。", "提示",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var sfd = new SaveFileDialog
        {
            Filter = "Excel文件 (*.xlsx)|*.xlsx",
            DefaultExt = "xlsx",
            FileName = $"生产数据导出_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx",
            Title = "导出生产数据"
        };

        if (sfd.ShowDialog() != DialogResult.OK)
            return;

        try
        {
            _lblStatus.Text = "正在导出...";
            _btnExport.Enabled = false;

            await Task.Run(() =>
            {
                ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

                using var package = new ExcelPackage(new FileInfo(sfd.FileName));

                // Summary sheet
                var wsSummary = package.Workbook.Worksheets.Add("汇总");
                wsSummary.Cells[1, 1].Value = "生产数据汇总报表";
                wsSummary.Cells[1, 1, 1, 6].Merge = true;
                wsSummary.Cells[1, 1].Style.Font.Size = 16;
                wsSummary.Cells[1, 1].Style.Font.Bold = true;
                wsSummary.Cells[1, 1].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
                wsSummary.Cells[2, 1].Value = $"查询范围: {_dtpFrom.Value:yyyy-MM-dd} 至 {_dtpTo.Value:yyyy-MM-dd}";
                wsSummary.Cells[2, 1, 2, 6].Merge = true;

                string[] headers = { "日期", "生产总数", "良品数", "不良品数", "良品率(%)", "分析备注" };
                for (int i = 0; i < headers.Length; i++)
                {
                    var cell = wsSummary.Cells[4, i + 1];
                    cell.Value = headers[i];
                    cell.Style.Font.Bold = true;
                    cell.Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                    cell.Style.Fill.BackgroundColor.SetColor(Color.FromArgb(70, 130, 180));
                    cell.Style.Font.Color.SetColor(Color.White);
                    cell.Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
                }

                int totalProd = 0, totalGood = 0, totalBad = 0;
                for (int r = 0; r < _currentReports.Count; r++)
                {
                    var report = _currentReports[r];
                    int rowIdx = r + 5;
                    wsSummary.Cells[rowIdx, 1].Value = report.ReportDate.ToString("yyyy-MM-dd");
                    wsSummary.Cells[rowIdx, 2].Value = report.TotalProductCount;
                    wsSummary.Cells[rowIdx, 3].Value = report.TotalGoodCount;
                    wsSummary.Cells[rowIdx, 4].Value = report.TotalBadCount;
                    wsSummary.Cells[rowIdx, 5].Value = report.AverageRate;
                    wsSummary.Cells[rowIdx, 6].Value = report.AverageRate >= 95 ? "达标" : "低于目标(95%)";

                    totalProd += report.TotalProductCount;
                    totalGood += report.TotalGoodCount;
                    totalBad += report.TotalBadCount;
                }

                int totalRow = _currentReports.Count + 5;
                wsSummary.Cells[totalRow, 1].Value = "合计";
                wsSummary.Cells[totalRow, 1].Style.Font.Bold = true;
                wsSummary.Cells[totalRow, 2].Value = totalProd;
                wsSummary.Cells[totalRow, 3].Value = totalGood;
                wsSummary.Cells[totalRow, 4].Value = totalBad;
                wsSummary.Cells[totalRow, 5].Value = totalProd > 0 ? Math.Round((double)totalGood / totalProd * 100, 2) : 0;
                wsSummary.Cells[totalRow, 5].Style.Font.Bold = true;

                wsSummary.Cells[wsSummary.Dimension.Address].AutoFitColumns();

                // Hourly data sheet
                if (_currentReports.Count > 0)
                {
                    var lastReport = _currentReports[^1];
                    if (lastReport.HourlyData != null && lastReport.HourlyData.Count > 0)
                    {
                        var wsHourly = package.Workbook.Worksheets.Add(
                            $"逐时数据_{lastReport.ReportDate:yyyyMMdd}");

                        string[] hHeaders = { "时间", "生产数量", "良品数", "不良品数", "生产率" };
                        for (int i = 0; i < hHeaders.Length; i++)
                        {
                            var cell = wsHourly.Cells[1, i + 1];
                            cell.Value = hHeaders[i];
                            cell.Style.Font.Bold = true;
                            cell.Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                            cell.Style.Fill.BackgroundColor.SetColor(Color.FromArgb(70, 130, 180));
                            cell.Style.Font.Color.SetColor(Color.White);
                        }

                        for (int r = 0; r < lastReport.HourlyData.Count; r++)
                        {
                            var hd = lastReport.HourlyData[r];
                            wsHourly.Cells[r + 2, 1].Value = hd.Timestamp.ToString("HH:mm");
                            wsHourly.Cells[r + 2, 2].Value = hd.ProductCount;
                            wsHourly.Cells[r + 2, 3].Value = hd.GoodCount;
                            wsHourly.Cells[r + 2, 4].Value = hd.BadCount;
                            wsHourly.Cells[r + 2, 5].Value = hd.ProductionRate;
                        }

                        wsHourly.Cells[wsHourly.Dimension.Address].AutoFitColumns();
                    }
                }

                package.Save();
            });

            _lblStatus.Text = $"导出成功 -- 文件: {Path.GetFileName(sfd.FileName)}";
            MessageBox.Show("生产数据导出成功。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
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
}
