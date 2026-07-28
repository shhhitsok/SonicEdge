using Microsoft.Win32;

namespace SonicEdge.Gaming.Services;

/// <summary>
/// Stops Windows Update from automatically rebooting the machine while a
/// user is signed in — no surprise restart countdown mid-session.
/// </summary>
public class UpdateAutoRestartTweak : ITweak
{
    private const string KeyPath = @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU";
    private const string ValueName = "NoAutoRebootWithLoggedOnUsers";

    public string Id => "update-auto-restart";
    public string Name => "Block update auto-restart while signed in";
    public string Description => "Windows Update won't force a reboot while you're signed in. Updates still install; you pick the restart moment.";
    public string Category => TweakCategories.Extras;
    public bool IsRisky => false;
    public bool RequiresReboot => false;

    public Dictionary<string, string?> CaptureCurrentState()
    {
        using var key = Registry.LocalMachine.OpenSubKey(KeyPath);
        return new Dictionary<string, string?>
        {
            [ValueName] = key?.GetValue(ValueName)?.ToString(),
        };
    }

    public void Apply(Action<string> log)
    {
        try
        {
            using var key = Registry.LocalMachine.CreateSubKey(KeyPath);
            key.SetValue(ValueName, 1, RegistryValueKind.DWord);
            log($"{Name}: automatic update reboots blocked while a user is signed in.");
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
            RegistryValueRestorer.RestoreDword(Registry.LocalMachine, KeyPath, ValueName,
                originalValues.GetValueOrDefault(ValueName));
            log($"{Name}: Windows Update restart policy restored.");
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
            using var key = Registry.LocalMachine.OpenSubKey(KeyPath);
            return key?.GetValue(ValueName) is int value && value == 1;
        }
        catch
        {
            return false;
        }
    }
}
