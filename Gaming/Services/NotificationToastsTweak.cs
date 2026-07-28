using Microsoft.Win32;

namespace SonicEdge.Gaming.Services;

/// <summary>
/// Disables notification toast popups globally — nothing steals focus
/// mid-game. Trade-off: you also won't see popups from mail, chat, etc.
/// (they still land in the notification center).
/// </summary>
public class NotificationToastsTweak : ITweak
{
    private const string KeyPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\PushNotifications";
    private const string ValueName = "ToastEnabled";

    public string Id => "notification-toasts";
    public string Name => "Disable notification popups";
    public string Description => "No toast popups stealing focus mid-game. Trade-off: it's global — all app popups are muted (still visible in notification center). Sign out/in to fully apply.";
    public string Category => TweakCategories.Services;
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
            log($"{Name}: notification popups disabled (sign out/in to fully apply).");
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
            // Windows default is toasts on.
            key.SetValue(ValueName, int.TryParse(original, out var parsed) ? parsed : 1, RegistryValueKind.DWord);
            log($"{Name}: notification popups restored (sign out/in to fully apply).");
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
