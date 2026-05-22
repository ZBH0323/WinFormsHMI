// 本项目为独立开发，参考了 PLC-CommunTools、HslCommunication 等开源项目的架构思想

namespace WinFormsHMI.UI.UserControls;

/// <summary>
/// Real-time curve chart drawn with GDI+. Displays temperature and pressure trends.
/// No WPF or LiveCharts dependencies.
/// </summary>
public class RealTimeCurve : UserControl
{
    private readonly List<double> _temperatureValues = new();
    private readonly List<double> _pressureValues = new();
    private readonly List<string> _timeLabels = new();
    private const int MaxPoints = 120;

    private static readonly Color TempLineColor = Color.OrangeRed;
    private static readonly Color PressureLineColor = Color.DodgerBlue;
    private static readonly Color GridColor = Color.FromArgb(220, 220, 220);
    private static readonly Color BackColorValue = Color.FromArgb(30, 30, 30);
    private static readonly Color TextColorValue = Color.FromArgb(200, 200, 200);
    private static readonly Color AxisColor = Color.FromArgb(180, 180, 180);

    private const int MarginLeft = 70;
    private const int MarginRight = 70;
    private const int MarginTop = 30;
    private const int MarginBottom = 50;
    private const int LegendHeight = 25;
    private const double TempMax = 100.0;
    private const double PressureMax = 2.0;

    public RealTimeCurve()
    {
        this.Dock = DockStyle.Fill;
        this.SetStyle(
            ControlStyles.DoubleBuffer |
            ControlStyles.UserPaint |
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.ResizeRedraw,
            true);
        this.BackColor = BackColorValue;

        for (int i = 0; i < MaxPoints; i++)
        {
            _temperatureValues.Add(0);
            _pressureValues.Add(0);
            _timeLabels.Add(DateTime.Now.AddSeconds(-(MaxPoints - i) * 0.5).ToString("HH:mm:ss"));
        }

        var refreshTimer = new System.Windows.Forms.Timer { Interval = 33 };
        refreshTimer.Tick += (s, e) => this.Invalidate();
        refreshTimer.Start();
    }

    public void AddDataPoint(double temperature, double pressure)
    {
        if (this.InvokeRequired)
        {
            this.BeginInvoke(() => AddDataPoint(temperature, pressure));
            return;
        }

        _temperatureValues.Add(temperature);
        _pressureValues.Add(double.IsNaN(pressure) ? (_pressureValues.Count > 0 ? _pressureValues[^1] : 0) : pressure);
        _timeLabels.Add(DateTime.Now.ToString("HH:mm:ss"));
        TrimExcess();
    }

    public void AddDataPointPressure(double pressure)
    {
        if (this.InvokeRequired)
        {
            this.BeginInvoke(() => AddDataPointPressure(pressure));
            return;
        }

        _temperatureValues.Add(_temperatureValues.Count > 0 ? _temperatureValues[^1] : 0);
        _pressureValues.Add(pressure);
        _timeLabels.Add(DateTime.Now.ToString("HH:mm:ss"));
        TrimExcess();
    }

    private void TrimExcess()
    {
        while (_temperatureValues.Count > MaxPoints) _temperatureValues.RemoveAt(0);
        while (_pressureValues.Count > MaxPoints) _pressureValues.RemoveAt(0);
        while (_timeLabels.Count > MaxPoints) _timeLabels.RemoveAt(0);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);

        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

        int w = this.Width;
        int h = this.Height;
        int plotLeft = MarginLeft;
        int plotRight = w - MarginRight;
        int plotTop = MarginTop;
        int plotBottom = h - MarginBottom - LegendHeight;
        float plotWidth = plotRight - plotLeft;
        float plotHeight = plotBottom - plotTop;

        if (plotWidth <= 0 || plotHeight <= 0) return;

        using var bgBrush = new SolidBrush(BackColorValue);
        g.FillRectangle(bgBrush, plotLeft, plotTop, plotWidth, plotHeight);

        using var gridPen = new Pen(GridColor, 1) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dot };
        for (int i = 0; i <= 5; i++)
        {
            float y = plotTop + (plotHeight / 5f) * i;
            g.DrawLine(gridPen, plotLeft, y, plotRight, y);

            double tempVal = TempMax - (TempMax / 5.0 * i);
            using var tempBrush = new SolidBrush(TempLineColor);
            var tempSize = g.MeasureString(tempVal.ToString("F0"), this.Font);
            g.DrawString(tempVal.ToString("F0"), this.Font, tempBrush, plotLeft - tempSize.Width - 4, y - tempSize.Height / 2);

            double pressVal = PressureMax - (PressureMax / 5.0 * i);
            using var pressBrush = new SolidBrush(PressureLineColor);
            g.DrawString(pressVal.ToString("F2"), this.Font, pressBrush, plotRight + 4, y - tempSize.Height / 2);
        }

        int labelCount = Math.Min(_timeLabels.Count, 8);
        for (int i = 0; i < labelCount; i++)
        {
            int idx = _timeLabels.Count - labelCount + i;
            if (idx < 0 || idx >= _timeLabels.Count) continue;
            float x = plotLeft + (plotWidth / (MaxPoints - 1)) * idx;
            using var xBrush = new SolidBrush(TextColorValue);
            var sz = g.MeasureString(_timeLabels[idx], this.Font);
            g.DrawString(_timeLabels[idx], this.Font, xBrush, x - sz.Width / 2, plotBottom + 4);
        }

        using var axisPen = new Pen(AxisColor, 1);
        g.DrawLine(axisPen, plotLeft, plotTop, plotLeft, plotBottom);
        g.DrawLine(axisPen, plotRight, plotTop, plotRight, plotBottom);
        g.DrawLine(axisPen, plotLeft, plotBottom, plotRight, plotBottom);

        using var titleBrush = new SolidBrush(TempLineColor);
        g.DrawString("温度 (C)", this.Font, titleBrush, plotLeft - 10, plotTop - 20);
        using var pressTitleBrush = new SolidBrush(PressureLineColor);
        var pts = g.MeasureString("压力 (MPa)", this.Font);
        g.DrawString("压力 (MPa)", this.Font, pressTitleBrush, plotRight - pts.Width + 10, plotTop - 20);

        if (_temperatureValues.Count >= 2)
        {
            using var tempPen = new Pen(TempLineColor, 2);
            for (int i = 1; i < _temperatureValues.Count; i++)
            {
                float x1 = plotLeft + (plotWidth / (MaxPoints - 1)) * (i - 1);
                float y1 = ClampY(plotTop + plotHeight - (float)(_temperatureValues[i - 1] / TempMax * plotHeight), plotTop, plotBottom);
                float x2 = plotLeft + (plotWidth / (MaxPoints - 1)) * i;
                float y2 = ClampY(plotTop + plotHeight - (float)(_temperatureValues[i] / TempMax * plotHeight), plotTop, plotBottom);
                g.DrawLine(tempPen, x1, y1, x2, y2);
            }
        }

        if (_pressureValues.Count >= 2)
        {
            using var pressPen = new Pen(PressureLineColor, 2);
            for (int i = 1; i < _pressureValues.Count; i++)
            {
                float x1 = plotLeft + (plotWidth / (MaxPoints - 1)) * (i - 1);
                float y1 = ClampY(plotTop + plotHeight - (float)(_pressureValues[i - 1] / PressureMax * plotHeight), plotTop, plotBottom);
                float x2 = plotLeft + (plotWidth / (MaxPoints - 1)) * i;
                float y2 = ClampY(plotTop + plotHeight - (float)(_pressureValues[i] / PressureMax * plotHeight), plotTop, plotBottom);
                g.DrawLine(pressPen, x1, y1, x2, y2);
            }
        }

        int legendY = h - LegendHeight + 4;
        int lcx = w / 2;
        using var tlp = new Pen(TempLineColor, 3);
        g.DrawLine(tlp, lcx - 120, legendY + 8, lcx - 90, legendY + 8);
        using var lb = new SolidBrush(TextColorValue);
        g.DrawString("温度 (C)", this.Font, lb, lcx - 85, legendY);
        using var plp = new Pen(PressureLineColor, 3);
        g.DrawLine(plp, lcx + 10, legendY + 8, lcx + 40, legendY + 8);
        g.DrawString("压力 (MPa)", this.Font, lb, lcx + 45, legendY);
    }

    private static float ClampY(float value, float min, float max)
    {
        return value < min ? min : value > max ? max : value;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _temperatureValues.Clear();
            _pressureValues.Clear();
            _timeLabels.Clear();
        }
        base.Dispose(disposing);
    }
}
