// 本项目为独立开发，参考了 PLC-CommunTools、HslCommunication 等开源项目的架构思想
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Resources;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using WinFormsHMI.Communication;
using WinFormsHMI.Core.Global;
using WinFormsHMI.Core.Interfaces;

namespace WinFormsHMI.UI.Forms;

public partial class MainForm : Form
{
    #region Injected Services

    private readonly IUserService _userService;
    private readonly IAlarmService _alarmService;
    private readonly IProductionService _productionService;
    private readonly ILogViewerService _logViewerService;
    private readonly CommunicationManager _commManager;
    private readonly IConfiguration _configuration;
    private readonly ILogger<MainForm> _logger;

    #endregion

    #region Controls

    private TreeView _treeView = null!;
    private Panel _mainPanel = null!;
    private StatusStrip _statusStrip = null!;
    private System.Windows.Forms.Timer _statusTimer = null!;

    private ToolStripStatusLabel _runtimeLabel = null!;
    private ToolStripStatusLabel _memoryLabel = null!;
    private ToolStripStatusLabel _connectionLabel = null!;
    private ToolStripStatusLabel _userLabel = null!;
    private ToolStripStatusLabel _languageLabel = null!;

    #endregion

    #region Fields

    private readonly long _startTick;
    private Form? _currentChildForm;
    private ResourceManager? _resourceManager;
    private bool _isDisposing;

    // Node tag constants
    private const string TagDeviceMonitor = "DeviceMonitor";
    private const string TagAlarmHistory = "AlarmHistory";
    private const string TagDataQuery = "DataQuery";
    private const string TagConfig = "Config";
    private const string TagDebug = "Debug";

    #endregion

    public MainForm(
        IUserService userService,
        IAlarmService alarmService,
        IProductionService productionService,
        ILogViewerService logViewerService,
        CommunicationManager commManager,
        IConfiguration configuration,
        ILogger<MainForm> logger)
    {
        _userService = userService ?? throw new ArgumentNullException(nameof(userService));
        _alarmService = alarmService ?? throw new ArgumentNullException(nameof(alarmService));
        _productionService = productionService ?? throw new ArgumentNullException(nameof(productionService));
        _logViewerService = logViewerService ?? throw new ArgumentNullException(nameof(logViewerService));
        _commManager = commManager ?? throw new ArgumentNullException(nameof(commManager));
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        _startTick = Environment.TickCount64;

        InitializeForm();
        InitializeControls();
        InitializeResourceManager();
        WireUpEvents();
        ApplyLocalizedTexts();

        ConfigureTreeViewByRole();
    }

    #region Initialization

    private void InitializeForm()
    {
        Text = $"{GlobalVariables.AppName} v{GlobalVariables.AppVersion}";
        Size = new Size(1280, 760);
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(1024, 600);
        WindowState = FormWindowState.Maximized;

        // Enable double buffering to reduce flicker
        DoubleBuffered = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.UserPaint |
                 ControlStyles.DoubleBuffer |
                 ControlStyles.ResizeRedraw |
                 ControlStyles.OptimizedDoubleBuffer, true);
        UpdateStyles();
    }

    private void InitializeControls()
    {
        // --- SplitContainer for left/right layout ---
        var splitContainer = new SplitContainer
        {
            Dock = DockStyle.Fill,
            FixedPanel = FixedPanel.Panel1,
            Panel1MinSize = 180,
            Panel2MinSize = 600,
            SplitterWidth = 3,
            BackColor = Color.FromArgb(240, 240, 240)
        };
        // SplitterDistance will be set in the Load event after form has its final size

        // --- Left panel: TreeView navigation ---
        _treeView = new TreeView
        {
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft YaHei", 10F, FontStyle.Regular),
            HideSelection = false,
            ItemHeight = 36,
            Indent = 20,
            BackColor = Color.FromArgb(43, 43, 43),
            ForeColor = Color.FromArgb(220, 220, 220),
            BorderStyle = BorderStyle.None
        };

        // Create navigation nodes
        var rootNode = new TreeNode("导航菜单")
        {
            ImageIndex = 0,
            SelectedImageIndex = 0
        };
        rootNode.Nodes.Add(new TreeNode("设备监控") { Tag = TagDeviceMonitor });
        rootNode.Nodes.Add(new TreeNode("报警管理") { Tag = TagAlarmHistory });
        rootNode.Nodes.Add(new TreeNode("数据查询") { Tag = TagDataQuery });
        rootNode.Nodes.Add(new TreeNode("系统配置") { Tag = TagConfig });
        rootNode.Nodes.Add(new TreeNode("通信调试") { Tag = TagDebug });

        _treeView.Nodes.Add(rootNode);
        _treeView.ExpandAll();

        // Wrap TreeView in a panel for padding/background styling
        var leftPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(43, 43, 43),
            Padding = new Padding(0, 8, 0, 0)
        };
        leftPanel.Controls.Add(_treeView);

        // --- Right panel: child form host ---
        _mainPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(240, 240, 240)
        };

        splitContainer.Panel1.Controls.Add(leftPanel);
        splitContainer.Panel2.Controls.Add(_mainPanel);

        Controls.Add(splitContainer);

        // --- Bottom: StatusStrip ---
        _statusStrip = new StatusStrip
        {
            Dock = DockStyle.Bottom,
            RenderMode = ToolStripRenderMode.Professional,
            SizingGrip = false
        };

        _runtimeLabel = new ToolStripStatusLabel
        {
            Text = "运行: 00:00:00",
            BorderSides = ToolStripStatusLabelBorderSides.Right,
            AutoSize = true,
            Padding = new Padding(8, 0, 8, 0)
        };

        _memoryLabel = new ToolStripStatusLabel
        {
            Text = "内存: 0 MB",
            BorderSides = ToolStripStatusLabelBorderSides.Right,
            AutoSize = true,
            Padding = new Padding(8, 0, 8, 0)
        };

        _connectionLabel = new ToolStripStatusLabel
        {
            Text = "● 未连接",
            ForeColor = Color.Red,
            BorderSides = ToolStripStatusLabelBorderSides.Right,
            AutoSize = true,
            Padding = new Padding(8, 0, 8, 0)
        };

        _userLabel = new ToolStripStatusLabel
        {
            Text = "用户: -",
            BorderSides = ToolStripStatusLabelBorderSides.Right,
            AutoSize = true,
            Padding = new Padding(8, 0, 8, 0)
        };

        _languageLabel = new ToolStripStatusLabel
        {
            Text = "中文",
            IsLink = true,
            AutoSize = true,
            Padding = new Padding(8, 0, 8, 0),
            ToolTipText = "点击切换语言 / Click to switch language"
        };

        // Spring label to push right-aligned items
        var springLabel = new ToolStripStatusLabel
        {
            Spring = true
        };

        _statusStrip.Items.AddRange(new ToolStripItem[]
        {
            _runtimeLabel,
            _memoryLabel,
            _connectionLabel,
            _userLabel,
            springLabel,
            _languageLabel
        });

        Controls.Add(_statusStrip);

        // --- Timer for status updates ---
        _statusTimer = new System.Windows.Forms.Timer
        {
            Interval = 1000,
            Enabled = false
        };
    }

    private void InitializeResourceManager()
    {
        try
        {
            _resourceManager = new ResourceManager("WinFormsHMI.UI.Resources.Strings", typeof(MainForm).Assembly);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to load resource manager, using default texts");
        }
    }

    private void WireUpEvents()
    {
        Load += MainForm_Load;
        FormClosing += MainForm_FormClosing;
        _treeView.AfterSelect += TreeView_AfterSelect;
        _statusTimer.Tick += StatusTimer_Tick;
        _languageLabel.Click += LanguageLabel_Click;
        _commManager.ConnectionChanged += CommManager_ConnectionChanged;
    }

    #endregion

    #region Event Handlers

    private void MainForm_Load(object? sender, EventArgs e)
    {
        // Fix SplitterDistance after form has its final size
        FixSplitterDistance();

        // Start the status refresh timer
        _statusTimer.Start();

        // Set current user display
        UpdateUserDisplay();

        // Update connection status display immediately
        UpdateConnectionDisplay();

        // Log startup
        _logger.LogInformation("MainForm loaded. User: {User}, Role: {Role}",
            GlobalVariables.CurrentUsername ?? "unknown",
            GlobalVariables.CurrentUserRole ?? "unknown");

        // Auto-select first node to show the initial form
        if (_treeView.Nodes.Count > 0 && _treeView.Nodes[0].Nodes.Count > 0)
        {
            _treeView.SelectedNode = _treeView.Nodes[0].Nodes[0];
        }
    }

    private void FixSplitterDistance()
    {
        // Find the SplitContainer and adjust its SplitterDistance safely
        foreach (Control c in Controls)
        {
            if (c is SplitContainer sc)
            {
                int minDistance = sc.Panel1MinSize;
                int maxDistance = sc.Width - sc.SplitterWidth - sc.Panel2MinSize;
                if (sc.SplitterDistance < minDistance || sc.SplitterDistance > maxDistance)
                {
                    sc.SplitterDistance = Math.Max(minDistance, Math.Min(220, maxDistance));
                }
                break;
            }
        }
    }

    private void MainForm_FormClosing(object? sender, FormClosingEventArgs e)
    {
        _isDisposing = true;

        _statusTimer.Stop();
        _statusTimer.Dispose();

        _commManager.ConnectionChanged -= CommManager_ConnectionChanged;

        DisposeChildForm();

        _logger.LogInformation("MainForm closing. Session duration: {Elapsed}",
            TimeSpan.FromMilliseconds(Environment.TickCount64 - _startTick));
    }

    private void TreeView_AfterSelect(object? sender, TreeViewEventArgs e)
    {
        if (e.Node?.Tag is string tag)
        {
            SwitchForm(tag);
        }
    }

    private void StatusTimer_Tick(object? sender, EventArgs e)
    {
        if (_isDisposing) return;

        try
        {
            UpdateRuntimeDisplay();
            UpdateMemoryDisplay();

            // Periodically refresh connection status (every 2 seconds)
            if ((Environment.TickCount64 - _startTick) % 2000 < 1000)
            {
                UpdateConnectionDisplay();
            }
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Status timer update error");
        }
    }

    private void LanguageLabel_Click(object? sender, EventArgs e)
    {
        SwitchLanguage();
    }

    private void CommManager_ConnectionChanged(object? sender, ConnectionChangedEventArgs e)
    {
        if (InvokeRequired)
        {
            Invoke(() => CommManager_ConnectionChanged(sender, e));
            return;
        }

        UpdateConnectionDisplay();
    }

    #endregion

    #region Status Bar Updates

    private void UpdateRuntimeDisplay()
    {
        long elapsed = Environment.TickCount64 - _startTick;
        var ts = TimeSpan.FromMilliseconds(elapsed);

        string uptimeText = GlobalVariables.CurrentLanguage == "zh-CN"
            ? $"运行: {ts.Days}天 {ts.Hours:D2}:{ts.Minutes:D2}:{ts.Seconds:D2}"
            : $"Uptime: {ts.Days}d {ts.Hours:D2}:{ts.Minutes:D2}:{ts.Seconds:D2}";

        if (_runtimeLabel.Text != uptimeText)
        {
            _runtimeLabel.Text = uptimeText;
        }
    }

    private void UpdateMemoryDisplay()
    {
        try
        {
            using var process = Process.GetCurrentProcess();
            long workingSet = process.WorkingSet64;
            double mb = workingSet / (1024.0 * 1024.0);

            string memoryText = GlobalVariables.CurrentLanguage == "zh-CN"
                ? $"内存: {mb:F1} MB"
                : $"Memory: {mb:F1} MB";

            if (_memoryLabel.Text != memoryText)
            {
                _memoryLabel.Text = memoryText;
            }
        }
        catch
        {
            // Swallow - Process access may fail in some contexts
        }
    }

    private void UpdateConnectionDisplay()
    {
        bool isConnected = _commManager.CurrentDevice?.IsConnected == true;
        string driver = _commManager.CurrentConfig?.Driver ?? "Unknown";

        if (isConnected)
        {
            _connectionLabel.Text = GlobalVariables.CurrentLanguage == "zh-CN"
                ? $"● 已连接 [{driver}]"
                : $"● Connected [{driver}]";
            _connectionLabel.ForeColor = Color.FromArgb(0, 150, 0);
        }
        else
        {
            _connectionLabel.Text = GlobalVariables.CurrentLanguage == "zh-CN"
                ? $"● 未连接 [{driver}]"
                : $"● Disconnected [{driver}]";
            _connectionLabel.ForeColor = Color.Red;
        }
    }

    private void UpdateUserDisplay()
    {
        string username = GlobalVariables.CurrentUsername ?? "-";
        string role = GlobalVariables.CurrentUserRole ?? "-";

        _userLabel.Text = GlobalVariables.CurrentLanguage == "zh-CN"
            ? $"用户: {username} [{role}]"
            : $"User: {username} [{role}]";
    }

    #endregion

    #region Form Switching

    private void SwitchForm(string formTag)
    {
        if (_isDisposing) return;

        try
        {
            DisposeChildForm();

            Form? newForm = formTag switch
            {
                TagDeviceMonitor => (Form?)Program.ServiceProvider.GetService(typeof(DeviceMonitorForm)),
                TagAlarmHistory => (Form?)Program.ServiceProvider.GetService(typeof(AlarmHistoryForm)),
                TagDataQuery => (Form?)Program.ServiceProvider.GetService(typeof(DataQueryForm)),
                TagConfig => (Form?)Program.ServiceProvider.GetService(typeof(ConfigForm)),
                TagDebug => (Form?)Program.ServiceProvider.GetService(typeof(DebugForm)),
                _ => null
            };

            if (newForm == null)
            {
                _logger.LogWarning("Failed to resolve form for tag: {Tag}", formTag);
                return;
            }

            newForm.TopLevel = false;
            newForm.FormBorderStyle = FormBorderStyle.None;
            newForm.Dock = DockStyle.Fill;
            newForm.Visible = true;

            _mainPanel.Controls.Add(newForm);
            newForm.BringToFront();

            _currentChildForm = newForm;

            _logger.LogDebug("Switched to form: {FormType}", newForm.GetType().Name);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error switching form for tag: {Tag}", formTag);
            MessageBox.Show($"切换界面失败: {ex.Message}", "错误",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void DisposeChildForm()
    {
        if (_currentChildForm != null && !_currentChildForm.IsDisposed)
        {
            _mainPanel.Controls.Remove(_currentChildForm);

            try
            {
                _currentChildForm.Dispose();
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "Error disposing child form {FormType}",
                    _currentChildForm.GetType().Name);
            }

            _currentChildForm = null;
        }
    }

    #endregion

    #region Role-Based Menu

    /// <summary>
    /// Configure tree view node visibility based on the current user's role.
    /// Admin: all nodes visible.
    /// Operator: 设备监控, 报警管理, 数据查询 visible. 系统配置 and 通信调试 hidden.
    /// Guest: only 设备监控 visible.
    /// </summary>
    private void ConfigureTreeViewByRole()
    {
        string role = GlobalVariables.CurrentUserRole ?? "Guest";

        // Role mappings: which tags are allowed for each role
        var rolePermissions = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase)
        {
            ["Admin"] = new() { TagDeviceMonitor, TagAlarmHistory, TagDataQuery, TagConfig, TagDebug },
            ["Operator"] = new() { TagDeviceMonitor, TagAlarmHistory, TagDataQuery },
            ["Guest"] = new() { TagDeviceMonitor }
        };

        if (!rolePermissions.TryGetValue(role, out var allowedTags))
        {
            allowedTags = rolePermissions["Guest"];
        }

        // In .NET 8, TreeNode does not have a Visible property.
        // Instead, we remove disallowed nodes from the tree.
        if (_treeView.Nodes.Count > 0)
        {
            var rootNode = _treeView.Nodes[0];
            var nodesToRemove = new List<TreeNode>();

            foreach (TreeNode node in rootNode.Nodes)
            {
                if (node.Tag is string tag && !allowedTags.Contains(tag))
                {
                    nodesToRemove.Add(node);
                }
            }

            foreach (var node in nodesToRemove)
            {
                rootNode.Nodes.Remove(node);
            }

            // If all nodes were removed, add back 设备监控 as a safety fallback
            if (rootNode.Nodes.Count == 0)
            {
                rootNode.Nodes.Add(new TreeNode("设备监控") { Tag = TagDeviceMonitor });
            }
        }
    }

    #endregion

    #region Language Switching

    private void SwitchLanguage()
    {
        string newLang = GlobalVariables.CurrentLanguage == "zh-CN" ? "en-US" : "zh-CN";
        GlobalVariables.CurrentLanguage = newLang;

        Thread.CurrentThread.CurrentUICulture = new CultureInfo(newLang);
        Thread.CurrentThread.CurrentCulture = new CultureInfo(newLang);

        ApplyLocalizedTexts();

        // Update connection display (has language-specific text)
        UpdateConnectionDisplay();
        UpdateUserDisplay();
    }

    private void ApplyLocalizedTexts()
    {
        bool isZh = GlobalVariables.CurrentLanguage == "zh-CN";

        // Title
        Text = $"{GlobalVariables.AppName} v{GlobalVariables.AppVersion}";

        // TreeView nodes
        if (_treeView.Nodes.Count > 0)
        {
            var rootNode = _treeView.Nodes[0];
            rootNode.Text = isZh ? "导航菜单" : "Navigation";

            foreach (TreeNode node in rootNode.Nodes)
            {
                if (node.Tag is string tag)
                {
                    node.Text = tag switch
                    {
                        TagDeviceMonitor => isZh ? "设备监控" : "Device Monitor",
                        TagAlarmHistory => isZh ? "报警管理" : "Alarm Manager",
                        TagDataQuery => isZh ? "数据查询" : "Data Query",
                        TagConfig => isZh ? "系统配置" : "System Config",
                        TagDebug => isZh ? "通信调试" : "Comm Debug",
                        _ => node.Text
                    };
                }
            }
        }

        // Status bar labels
        _languageLabel.Text = isZh ? "English" : "中文";
        _languageLabel.ToolTipText = isZh ? "点击切换为英文" : "Click to switch to Chinese";

        // Update runtime/memory labels (periodic update will handle language format)
        UpdateRuntimeDisplay();
        UpdateMemoryDisplay();
    }

    #endregion

    #region Cleanup

    /// <summary>
    /// Clean up any resources being used.
    /// </summary>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _isDisposing = true;

            if (_statusTimer != null)
            {
                _statusTimer.Stop();
                _statusTimer.Dispose();
            }

            if (_commManager != null)
            {
                _commManager.ConnectionChanged -= CommManager_ConnectionChanged;
            }

            DisposeChildForm();
        }

        base.Dispose(disposing);
    }

    #endregion
}
