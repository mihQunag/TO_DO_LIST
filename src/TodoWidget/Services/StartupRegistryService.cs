using Microsoft.Win32;

namespace TodoWidget.Services;

public sealed class StartupRegistryService
{
    public const string DefaultRunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    public const string DefaultAppName = "TodoWidget";

    private readonly string _runKeyPath;
    private readonly string _appName;

    public StartupRegistryService(string runKeyPath = DefaultRunKeyPath, string appName = DefaultAppName)
    {
        _runKeyPath = runKeyPath;
        _appName = appName;
    }

    public bool IsEnabled()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(_runKeyPath, writable: false);
            var value = key?.GetValue(_appName) as string;
            return !string.IsNullOrWhiteSpace(value);
        }
        catch
        {
            return false;
        }
    }

    public bool SetEnabled(bool enabled, string? executablePath = null)
    {
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(_runKeyPath, writable: true);
            if (key is null)
                return false;

            if (enabled)
            {
                var path = string.IsNullOrWhiteSpace(executablePath)
                    ? Environment.ProcessPath
                    : executablePath.Trim();

                if (string.IsNullOrWhiteSpace(path))
                    return false;

                key.SetValue(_appName, $"\"{path}\"");
            }
            else
            {
                key.DeleteValue(_appName, throwOnMissingValue: false);
            }

            return true;
        }
        catch
        {
            return false;
        }
    }
}
