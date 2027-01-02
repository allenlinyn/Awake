using Microsoft.Win32;

namespace Awake.Modern;

internal static class StartupRegistration
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    internal const string StartupArgument = "--startup";
#if DEBUG
    private const string EntryName = "Awake.Debug";
#else
    private const string EntryName = "Awake";
#endif

    public static bool IsEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: false);
        return key?.GetValue(EntryName) is string;
    }

    public static void SetEnabled(bool enabled)
    {
        if (enabled)
        {
            string executable = Environment.ProcessPath ?? throw new InvalidOperationException("The executable path is unavailable.");
            using var key = Registry.CurrentUser.CreateSubKey(RunKeyPath, writable: true)
                ?? throw new InvalidOperationException("The startup registry key could not be opened.");
            key.SetValue(EntryName, $"\"{executable}\" {StartupArgument}", RegistryValueKind.String);
            return;
        }

        using var existingKey = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true);
        existingKey?.DeleteValue(EntryName, throwOnMissingValue: false);
    }
}
