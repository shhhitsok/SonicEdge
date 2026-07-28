using Microsoft.Win32;

namespace SonicEdge.Gaming.Services;

/// <summary>
/// Turns off taskbar/Start/window transparency effects (acrylic/mica blur),
/// which cost a little GPU compositing work for pure cosmetics.
/// </summary>
public class TransparencyTweak : ITweak
{
    private const string KeyPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Themes\Personalize";
    private const string ValueName = "EnableTransparency";

    public string Id => "transparency";
    public string Name => "Disable transparency effects";
    public string Description => "Turns off acrylic/blur effects on the taskbar, Start menu and windows. Takes effect immediately.";
    public string Category => TweakCategories.Extras;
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
            key.SetValue(ValueName, 0, RegistryValueKind.DWord);
            log($"{Name}: transparency effects disabled.");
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
            using var key = Registry.CurrentUser.CreateSubKey(KeyPath);
            // Windows default is transparency on.
            key.SetValue(ValueName, int.TryParse(original, out var parsed) ? parsed : 1, RegistryValueKind.DWord);
            log($"{Name}: transparency setting restored.");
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
            return key?.GetValue(ValueName) is int value && value == 0;
        }
        catch
        {
            return false;
        }
    }
}
