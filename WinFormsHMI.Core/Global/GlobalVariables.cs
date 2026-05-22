// 本项目为独立开发，参考了 PLC-CommunTools、HslCommunication 等开源项目的架构思想

using System.Collections.Concurrent;

namespace WinFormsHMI.Core.Global;

public static class GlobalVariables
{
    public const string AppName = "WinFormsHMI";
    public const string AppVersion = "1.0.0";
    public const string MutexName = "WinFormsHMI_SingleInstance";
    public const string RegistryAutoStartKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

    public static string? CurrentUsername { get; set; }
    public static string? CurrentUserRole { get; set; }
    public static string CurrentLanguage { get; set; } = "zh-CN";
    public static ConcurrentDictionary<string, object> DataCache { get; } = new();
}
