// 本项目为独立开发，参考了 PLC-CommunTools、HslCommunication 等开源项目的架构思想
namespace WinFormsHMI.UI.UserControls;

public class DeviceStatusCard : UserControl
{
    private readonly Label _titleLabel;
    private readonly Label _valueLabel;
    private readonly Label _unitLabel;
    private readonly Panel _statusLight;

    public string CardTitle
    {
        get => _titleLabel.Text;
        set => _titleLabel.Text = value;
    }

    public string DisplayValue
    {
        get => _valueLabel.Text;
        set => _valueLabel.Text = value;
    }

    public string Unit
    {
        get => _unitLabel.Text;
        set => _unitLabel.Text = value;
    }

    public bool IsAlarm
    {
        set => _statusLight.BackColor = value ? Color.Red : Color.LimeGreen;
    }

    public DeviceStatusCard()
    {
        this.Size = new Size(250, 200);
        this.BorderStyle = BorderStyle.FixedSingle;
        this.SetStyle(ControlStyles.DoubleBuffer | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint, true);
        this.BackColor = Color.White;

        _titleLabel = new Label
        {
            Location = new Point(10, 10),
            Size = new Size(230, 25),
            Font = new Font("Microsoft YaHei", 12, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleCenter,
            Dock = DockStyle.None
        };

        _valueLabel = new Label
        {
            Location = new Point(10, 60),
            Size = new Size(180, 60),
            Font = new Font("Consolas", 28, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleCenter,
            ForeColor = Color.DodgerBlue,
            Dock = DockStyle.None
        };

        _unitLabel = new Label
        {
            Location = new Point(195, 80),
            Size = new Size(45, 20),
            Font = new Font("Microsoft YaHei", 10),
            Text = "",
            Dock = DockStyle.None
        };

        _statusLight = new Panel
        {
            Location = new Point(10, 140),
            Size = new Size(30, 30),
            BackColor = Color.LimeGreen
        };
        // Make it round using Region
        using (var gp = new System.Drawing.Drawing2D.GraphicsPath())
        {
            gp.AddEllipse(0, 0, 28, 28);
            _statusLight.Region = new Region(gp);
        }

        this.Controls.AddRange(new Control[] { _titleLabel, _valueLabel, _unitLabel, _statusLight });
    }

    public void SetAlarm(bool isAlarm)
    {
        _statusLight.BackColor = isAlarm ? Color.Red : Color.LimeGreen;
    }
}
