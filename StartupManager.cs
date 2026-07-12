using Microsoft.Win32;

namespace P4ThermalGuard;

internal static class StartupManager
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "P4ThermalGuard";

    public static bool IsEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath);
        var registeredCommand = key?.GetValue(ValueName) as string;
        return string.Equals(registeredCommand, CurrentCommand, StringComparison.OrdinalIgnoreCase);
    }

    public static void SetEnabled(bool enabled)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKeyPath, writable: true)
            ?? throw new InvalidOperationException("无法打开 Windows 启动项注册表。 ");

        if (enabled)
            key.SetValue(ValueName, CurrentCommand, RegistryValueKind.String);
        else
            key.DeleteValue(ValueName, throwOnMissingValue: false);
    }

    private static string CurrentCommand => $"\"{Environment.ProcessPath
        ?? throw new InvalidOperationException("无法确定程序路径。 ")}\"";
}
