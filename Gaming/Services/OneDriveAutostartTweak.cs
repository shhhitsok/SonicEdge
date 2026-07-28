using Microsoft.Win32;

namespace SonicEdge.Gaming.Services;

/// <summary>
/// Removes OneDrive from startup for the current user. OneDrive itself stays
/// installed and can still be launched manually — it just stops syncing and
/// scanning automatically at every sign-in. Revert restores the exact
/// original autostart command line.
/// </summary>
public class OneDriveAutostartTweak : ITweak
{
    private const string RunKeyPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "OneDrive";

    public string Id => "onedrive-autostart";
    public string Name => "Stop OneDrive starting with Windows";
    public string Description => "OneDrive stays installed but no longer launches and syncs at sign-in. Trade-off: files stop syncing until you start it manually.";
    public string Category => TweakCategories.Services;
    public bool IsRisky => false;
    public bool RequiresReboot => false;

    public Dictionary<string, string?> CaptureCurrentState()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath);
        return new Dictionary<string, string?>
        {
            [ValueName] = key?.GetValue(ValueName)?.ToString(),
        };
    }

    public void Apply(Action<string> log)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true);
            if (key?.GetValue(ValueName) is null)
            {
                log($"{Name}: OneDrive has no autostart entry on this account — nothing to do.");
                return;
            }
            key.DeleteValue(ValueName, throwOnMissingValue: false);
            log($"{Name}: OneDrive autostart removed (takes effect at next sign-in).");
        }
        catch (Exception ex)
        {
            log($"{Name}: failed to apply — {ex.Message}");
        }
    }

    public void Revert(Dictionary<string, string?> originalValues, Action<string> log)
    {
        try
        {
            var originalCommand = originalValues.GetValueOrDefault(ValueName);
            if (string.IsNullOrEmpty(originalCommand))
            {
                log($"{Name}: no original OneDrive autostart entry in the baseline — nothing to restore.");
                return;
            }
            using var key = Registry.CurrentUser.CreateSubKey(RunKeyPath);
            key.SetValue(ValueName, originalCommand, RegistryValueKind.String);
            log($"{Name}: OneDrive autostart restored (takes effect at next sign-in).");
        }
        catch (Exception ex)
        {
            log($"{Name}: failed to revert — {ex.Message}");
        }
    }

    public bool IsApplied()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath);
            return key?.GetValue(ValueName) is null;
        }
        catch
        {
            return false;
        }
    }
}
