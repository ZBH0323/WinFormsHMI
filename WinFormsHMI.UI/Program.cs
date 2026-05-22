// 本项目为独立开发，参考了 PLC-CommunTools、HslCommunication 等开源项目的架构思想
using System.IO;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NLog.Extensions.Logging;
using WinFormsHMI.Business.Services;
using WinFormsHMI.Communication;
using WinFormsHMI.Communication.Devices;
using WinFormsHMI.Core.Global;
using WinFormsHMI.Core.Interfaces;
using WinFormsHMI.Core.Models;
using WinFormsHMI.DataAccess;
using WinFormsHMI.DataAccess.Repositories;
using WinFormsHMI.UI.Forms;

namespace WinFormsHMI.UI;

// Non-static wrapper class for ILogger<T> (ILogger<Program> is invalid because Program is static)
internal sealed class AppLogger { }

internal static class Program
{
    public static IServiceProvider ServiceProvider { get; private set; } = null!;
    private static Mutex? _mutex;

    [STAThread]
    static void Main()
    {
        // Single instance check
        _mutex = new Mutex(true, GlobalVariables.MutexName, out bool createdNew);
        if (!createdNew)
        {
            MessageBox.Show("程序已在运行中", "WinForms HMI", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        // Configure DI first (needed for exception handlers)
        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
            .Build();

        var services = new ServiceCollection();
        ConfigureServices(services, configuration);
        ServiceProvider = services.BuildServiceProvider();

        // Global exception handling (after ServiceProvider is available)
        Application.ThreadException += (s, e) =>
        {
            var logger = ServiceProvider.GetService<ILogger<AppLogger>>();
            logger?.LogError(e.Exception, "UI线程异常");
            MessageBox.Show($"发生未处理异常:\n{e.Exception.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        };
        AppDomain.CurrentDomain.UnhandledException += (s, e) =>
        {
            var logger = ServiceProvider.GetService<ILogger<AppLogger>>();
            logger?.LogError(e.ExceptionObject as Exception, "未处理异常");
        };

        // Initialize communication manager
        var commManager = ServiceProvider.GetRequiredService<CommunicationManager>();
        try
        {
            commManager.InitializeAsync(configuration).GetAwaiter().GetResult();
        }
        catch (AggregateException ae) when (ae.InnerException != null)
        {
            var logger = ServiceProvider.GetService<ILogger<AppLogger>>();
            logger?.LogError(ae.InnerException, "通信管理器初始化失败");
            MessageBox.Show($"通信初始化失败:\n{ae.InnerException.Message}\n\n程序将以离线模式启动。", "警告",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (Exception ex)
        {
            var logger = ServiceProvider.GetService<ILogger<AppLogger>>();
            logger?.LogError(ex, "通信管理器初始化失败");
            MessageBox.Show($"通信初始化失败:\n{ex.Message}\n\n程序将以离线模式启动。", "警告",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        // Initialize alarm service
        try
        {
            var alarmService = ServiceProvider.GetRequiredService<IAlarmService>();
            alarmService.InitializeAsync().GetAwaiter().GetResult();
        }
        catch (Exception ex)
        {
            var logger = ServiceProvider.GetService<ILogger<AppLogger>>();
            logger?.LogError(ex, "报警服务初始化失败");
        }

        // Initialize production service
        try
        {
            var prodService = ServiceProvider.GetRequiredService<IProductionService>();
            prodService.InitializeAsync().GetAwaiter().GetResult();
        }
        catch (Exception ex)
        {
            var logger = ServiceProvider.GetService<ILogger<AppLogger>>();
            logger?.LogError(ex, "产量服务初始化失败");
        }

        // Run data retention cleanup (non-critical, fire and forget)
        var retentionService = ServiceProvider.GetRequiredService<DataRetentionService>();
        Task.Run(async () =>
        {
            try { await retentionService.CleanupAsync(); }
            catch (Exception ex)
            {
                var logger = ServiceProvider.GetService<ILogger<AppLogger>>();
                logger?.LogError(ex, "数据清理失败");
            }
        });

        // Start data polling
        commManager.StartDataPolling();

        // Show login form
        Application.Run(new LoginForm());
    }

    private static void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
        // Logging
        services.AddLogging(builder =>
        {
            builder.ClearProviders();
            builder.SetMinimumLevel(LogLevel.Trace);
            builder.AddNLog("NLog.config");
        });

        // Configuration
        services.AddSingleton(configuration);
        var appConfig = new AppConfig();
        configuration.Bind(appConfig);
        services.AddSingleton(appConfig);

        // Database
        string dbPath = Path.Combine(AppContext.BaseDirectory, "Data", "winformshmi.db");
        Directory.CreateDirectory(Path.GetDirectoryName(dbPath)!);
        services.AddSingleton(new SQLiteHelper(dbPath,
            new LoggerFactory().CreateLogger<SQLiteHelper>()));

        // Repositories
        services.AddSingleton<UserRepository>();
        services.AddSingleton<AlarmRepository>();
        services.AddSingleton<ProductionRepository>();
        services.AddSingleton<LogRepository>();

        // Services
        services.AddSingleton<IUserService, UserService>();
        services.AddSingleton<IAlarmService, AlarmService>();
        services.AddSingleton<IProductionService, ProductionService>();
        services.AddSingleton<ILogViewerService, LogViewerService>();

        // Communication
        services.AddSingleton<CommunicationManager>();

        // Data maintenance (factory registration to resolve SQLiteHelper properly)
        var dbConfig = appConfig.Database;
        services.AddSingleton(sp => new DatabaseBackupService(dbPath, dbConfig.BackupTime,
            new LoggerFactory().CreateLogger<DatabaseBackupService>()));
        services.AddSingleton(sp => new DataRetentionService(
            sp.GetRequiredService<SQLiteHelper>(), dbConfig.RetentionDays,
            new LoggerFactory().CreateLogger<DataRetentionService>()));

        // Forms
        services.AddTransient<LoginForm>();
        services.AddTransient<MainForm>();
        services.AddTransient<DeviceMonitorForm>();
        services.AddTransient<AlarmHistoryForm>();
        services.AddTransient<DataQueryForm>();
        services.AddTransient<ConfigForm>();
        services.AddTransient<DebugForm>();
    }
}
