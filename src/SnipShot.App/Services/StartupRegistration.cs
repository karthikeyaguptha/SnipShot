using Microsoft.Win32;
using SnipShot.Core;

namespace SnipShot.Services;

/// <summary>"Run at startup" via HKCU\Software\Microsoft\Windows\CurrentVersion\Run (no admin rights needed).</summary>
internal static class StartupRegistration
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";

    public static void Apply(bool enabled)
    {
        using RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true)
                                ?? Registry.CurrentUser.CreateSubKey(RunKeyPath);

        if (enabled)
        {
            string? exe = Environment.ProcessPath;
            if (!string.IsNullOrEmpty(exe))
                key.SetValue(AppInfo.Name, "\"" + exe + "\"");
        }
        else
        {
            key.DeleteValue(AppInfo.Name, throwOnMissingValue: false);
        }
    }
}
