using Microsoft.Win32;

namespace SonicEdge.Gaming.Services;

/// <summary>
/// Globally disables UWP background app access for the current user.
/// On some newer Windows 11 builds this global switch is no longer honored
/// for every app — the per-app settings win.
/// </summary>
public class BackgroundAppsTweak : ITweak
{
    private const string KeyPath = @"Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications";
    private const string ValueName = "GlobalUserDisabled";

    public string Id => "background-apps";
    public string Name => "Disable background apps";
    public string Description => "Stops Store apps from running in the background. Note: some newer Windows 11 builds ignore this global switch for certain apps.";
    public string Category => TweakCategories.Gaming;
    public bool IsRisky => false;
    public bool RequiresReboot => false;

    public Dictionary<string, string?> CaptureCurrentState()
    {
        using var key = Registry.CurrentUser.OpenSubKey(KeyPath);
        return new Dictionary<string, string?>
        {
            [ValueName] = key?.GetValue(ValueName)?.ToString(),
        };
    }

    public void Apply(Action<string> log)
    {
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(KeyPath);
            key.SetValue(ValueName, 1, RegistryValueKind.DWord);
            log($"{Name}: background app access disabled (may not cover every app on newer Windows 11 builds).");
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
            var original = originalValues.GetValueOrDefault(ValueName);
            var value = int.TryParse(original, out var parsed) ? parsed : 0;

            using var key = Registry.CurrentUser.CreateSubKey(KeyPath);
            key.SetValue(ValueName, value, RegistryValueKind.DWord);
            log($"{Name}: background app access restored.");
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
            using var key = Registry.CurrentUser.OpenSubKey(KeyPath);
            return key?.GetValue(ValueName) is int value && value == 1;
        }
        catch
        {
            return false;
        }
    }
}
