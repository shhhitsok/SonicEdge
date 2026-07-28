using Microsoft.Win32;

namespace SonicEdge.Gaming.Services;

/// <summary>
/// Turns off the Content Delivery Manager fluff: tips, "welcome experiences",
/// Start-menu app suggestions, Spotlight promos, and silent auto-install of
/// promoted Store apps.
/// </summary>
public class ContentSuggestionsTweak : ITweak
{
    private const string KeyPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\ContentDeliveryManager";

    private static readonly string[] ValueNames =
    {
        "SystemPaneSuggestionsEnabled",     // Start menu suggestions
        "SubscribedContent-338388Enabled",  // Start suggestions
        "SubscribedContent-338389Enabled",  // Tips & tricks
        "SubscribedContent-310093Enabled",  // "Welcome experience" after updates
        "SoftLandingEnabled",               // Tips about Windows
        "SilentInstalledAppsEnabled",       // Auto-install of promoted Store apps
    };

    public string Id => "content-suggestions";
    public string Name => "Disable tips, suggestions & promoted apps";
    public string Description => "Stops Windows tips, welcome screens, Start-menu app suggestions and silent installs of promoted Store apps.";
    public string Category => TweakCategories.Extras;
    public bool IsRisky => false;
    public bool RequiresReboot => false;

    public Dictionary<string, string?> CaptureCurrentState()
    {
        using var key = Registry.CurrentUser.OpenSubKey(KeyPath);
        var state = new Dictionary<string, string?>();
        foreach (var valueName in ValueNames)
        {
            state[valueName] = key?.GetValue(valueName)?.ToString();
        }
        return state;
    }

    public void Apply(Action<string> log)
    {
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(KeyPath);
            foreach (var valueName in ValueNames)
            {
                key.SetValue(valueName, 0, RegistryValueKind.DWord);
            }
            log($"{Name}: tips, suggestions and promoted-app installs disabled.");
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
            foreach (var valueName in ValueNames)
            {
                RegistryValueRestorer.RestoreDword(Registry.CurrentUser, KeyPath, valueName,
                    originalValues.GetValueOrDefault(valueName));
            }
            log($"{Name}: suggestion settings restored.");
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
            if (key is null)
            {
                return false;
            }
            foreach (var valueName in ValueNames)
            {
                if (key.GetValue(valueName) is not int value || value != 0)
                {
                    return false;
                }
            }
            return true;
        }
        catch
        {
            return false;
        }
    }
}
