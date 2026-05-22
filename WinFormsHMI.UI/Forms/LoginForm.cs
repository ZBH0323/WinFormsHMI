// 本项目为独立开发，参考了 PLC-CommunTools、HslCommunication 等开源项目的架构思想
using Microsoft.Extensions.DependencyInjection;
using WinFormsHMI.Core.Global;
using WinFormsHMI.Core.Interfaces;

namespace WinFormsHMI.UI.Forms;

public class LoginForm : Form
{
    private readonly IUserService _userService;
    private TextBox _txtUsername = null!;
    private TextBox _txtPassword = null!;
    private Button _btnLogin = null!;
    private Button _btnCancel = null!;
    private Label _lblError = null!;
    private MainForm? _mainForm;

    public LoginForm() : this(Program.ServiceProvider.GetRequiredService<IUserService>())
    {
    }

    public LoginForm(IUserService userService)
    {
        _userService = userService ?? throw new ArgumentNullException(nameof(userService));
        InitializeComponent();
    }

    private void InitializeComponent()
    {
        string fontFamily = "Microsoft YaHei";

        this.Text = "WinForms HMI";
        this.Size = new Size(460, 500);
        this.FormBorderStyle = FormBorderStyle.FixedDialog;
        this.StartPosition = FormStartPosition.CenterScreen;
        this.MaximizeBox = false;
        this.MinimizeBox = false;
        this.BackColor = Color.FromArgb(245, 247, 250);
        this.KeyPreview = true;
        this.KeyDown += (s, e) =>
        {
            if (e.KeyCode == Keys.Enter) _ = PerformLoginAsync();
            if (e.KeyCode == Keys.Escape) Application.Exit();
        };

        // Top spacing
        int topY = 40;

        // Title
        var lblTitle = new Label
        {
            Text = "WinForms HMI",
            Font = new Font(fontFamily, 22F, FontStyle.Bold),
            ForeColor = Color.FromArgb(30, 40, 50),
            TextAlign = ContentAlignment.MiddleCenter,
            Location = new Point(0, topY),
            Size = new Size(444, 45),
            AutoSize = false
        };
        topY += 55;

        // Subtitle
        var lblSubtitle = new Label
        {
            Text = "工业上位机监控系统",
            Font = new Font(fontFamily, 10F),
            ForeColor = Color.FromArgb(120, 130, 140),
            TextAlign = ContentAlignment.MiddleCenter,
            Location = new Point(0, topY),
            Size = new Size(444, 22),
            AutoSize = false
        };
        topY += 40;

        // White card
        int cardX = 40;
        int cardW = 364;

        var cardPanel = new Panel
        {
            Location = new Point(cardX, topY),
            Size = new Size(cardW, 210),
            BackColor = Color.White,
            Padding = new Padding(24)
        };

        int cy = 22;

        // Username label
        var lblUsername = new Label
        {
            Text = "用户名",
            Font = new Font(fontFamily, 9F),
            ForeColor = Color.FromArgb(70, 80, 90),
            Location = new Point(24, cy),
            Size = new Size(316, 18),
            AutoSize = false
        };
        cy += 22;

        // Username textbox
        _txtUsername = new TextBox
        {
            Font = new Font(fontFamily, 10F),
            Location = new Point(24, cy),
            Size = new Size(316, 34),
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = Color.FromArgb(248, 249, 250)
        };
        cy += 48;

        // Password label
        var lblPassword = new Label
        {
            Text = "密码",
            Font = new Font(fontFamily, 9F),
            ForeColor = Color.FromArgb(70, 80, 90),
            Location = new Point(24, cy),
            Size = new Size(316, 18),
            AutoSize = false
        };
        cy += 22;

        // Password textbox
        _txtPassword = new TextBox
        {
            Font = new Font(fontFamily, 10F),
            Location = new Point(24, cy),
            Size = new Size(316, 34),
            PasswordChar = '●',
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = Color.FromArgb(248, 249, 250)
        };
        cy += 44;

        // Error label (hidden)
        _lblError = new Label
        {
            Font = new Font(fontFamily, 8F),
            ForeColor = Color.FromArgb(220, 53, 69),
            Location = new Point(24, cy + 6),
            Size = new Size(316, 20),
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleCenter,
            Visible = false
        };

        cardPanel.Controls.AddRange(new Control[]
        {
            lblUsername, _txtUsername,
            lblPassword, _txtPassword,
            _lblError
        });

        topY += cardPanel.Height + 25;

        // Buttons
        int btnW = 175;
        int btnH = 44;
        int btnGap = 14;
        int btnLeft = cardX + (cardW - btnW * 2 - btnGap) / 2;

        _btnLogin = new Button
        {
            Text = "登录",
            Font = new Font(fontFamily, 11F, FontStyle.Bold),
            Location = new Point(btnLeft, topY),
            Size = new Size(btnW, btnH),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(13, 110, 253),
            ForeColor = Color.White,
            Cursor = Cursors.Hand,
            UseVisualStyleBackColor = false
        };
        _btnLogin.FlatAppearance.BorderSize = 0;
        _btnLogin.Click += async (s, e) => await PerformLoginAsync();

        _btnCancel = new Button
        {
            Text = "取消",
            Font = new Font(fontFamily, 11F),
            Location = new Point(btnLeft + btnW + btnGap, topY),
            Size = new Size(btnW, btnH),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(233, 236, 239),
            ForeColor = Color.FromArgb(70, 80, 90),
            Cursor = Cursors.Hand,
            UseVisualStyleBackColor = false
        };
        _btnCancel.FlatAppearance.BorderSize = 0;
        _btnCancel.Click += (s, e) => Application.Exit();

        topY += btnH + 20;

        // Version
        var lblVersion = new Label
        {
            Text = "v" + GlobalVariables.AppVersion + "  |  .NET 8  |  WinForms",
            Font = new Font(fontFamily, 7.5F),
            ForeColor = Color.FromArgb(170, 180, 190),
            TextAlign = ContentAlignment.MiddleCenter,
            Location = new Point(0, topY),
            Size = new Size(444, 18),
            AutoSize = false
        };

        this.Controls.AddRange(new Control[]
        {
            lblTitle, lblSubtitle,
            cardPanel,
            _btnLogin, _btnCancel,
            lblVersion
        });

        this.Load += (s, e) => _txtUsername.Focus();
    }

    private async Task PerformLoginAsync()
    {
        var username = _txtUsername.Text.Trim();
        var password = _txtPassword.Text;

        if (string.IsNullOrWhiteSpace(username))
        {
            ShowError("请输入用户名");
            _txtUsername.Focus();
            return;
        }

        if (string.IsNullOrWhiteSpace(password))
        {
            ShowError("请输入密码");
            _txtPassword.Focus();
            return;
        }

        _btnLogin.Enabled = false;
        _btnLogin.Text = "登录中...";
        _lblError.Visible = false;

        try
        {
            var result = await _userService.LoginAsync(username, password);

            if (result.IsSuccess && result.Data != null)
            {
                GlobalVariables.CurrentUsername = result.Data.Username;
                GlobalVariables.CurrentUserRole = result.Data.Role;

                _txtPassword.Clear();

                try
                {
                    _mainForm = new MainForm(
                        Program.ServiceProvider.GetRequiredService<IUserService>(),
                        Program.ServiceProvider.GetRequiredService<IAlarmService>(),
                        Program.ServiceProvider.GetRequiredService<IProductionService>(),
                        Program.ServiceProvider.GetRequiredService<ILogViewerService>(),
                        Program.ServiceProvider.GetRequiredService<Communication.CommunicationManager>(),
                        Program.ServiceProvider.GetRequiredService<Microsoft.Extensions.Configuration.IConfiguration>(),
                        Program.ServiceProvider.GetRequiredService<Microsoft.Extensions.Logging.ILogger<MainForm>>()
                    );
                    _mainForm.FormClosed += MainForm_FormClosed;

                    this.Hide();
                    _mainForm.Show();
                }
                catch (Exception ex)
                {
                    ShowError("主界面加载失败: " + ex.Message);
                }
            }
            else
            {
                ShowError(result.Message);
                _txtPassword.SelectAll();
                _txtPassword.Focus();
            }
        }
        catch (Exception ex)
        {
            ShowError("登录异常: " + ex.Message);
        }
        finally
        {
            _btnLogin.Enabled = true;
            _btnLogin.Text = "登录";
        }
    }

    private void ShowError(string message)
    {
        _lblError.Text = message;
        _lblError.Visible = true;
    }

    private void MainForm_FormClosed(object? sender, FormClosedEventArgs e)
    {
        if (_mainForm != null)
        {
            _mainForm.FormClosed -= MainForm_FormClosed;
            _mainForm.Dispose();
            _mainForm = null;
        }

        GlobalVariables.CurrentUsername = null;
        GlobalVariables.CurrentUserRole = null;

        _txtPassword.Clear();
        _lblError.Visible = false;
        this.Show();
        this.Activate();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (_mainForm != null && !_mainForm.IsDisposed)
        {
            _mainForm.FormClosed -= MainForm_FormClosed;
            _mainForm.Close();
            _mainForm.Dispose();
            _mainForm = null;
        }

        base.OnFormClosing(e);
    }
}
