using Microsoft.Win32;

namespace SonicEdge.Gaming.Services;

/// <summary>
/// Switches Windows visual effects to "Adjust for best performance"
/// (disables animations, shadows and transparency effects).
/// </summary>
public class VisualEffectsTweak : ITweak
{
    private const string KeyPath = @"Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects";
    private const string ValueName = "VisualFXSetting";
    private const int BestPerformance = 2;
    private const int LetWindowsDecide = 0;

    public string Id => "visual-effects";
    public string Name => "Visual effects → best performance";
    public string Description => "Sets visual effects to \"Adjust for best performance\". Some changes show after signing out and back in.";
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
            key.SetValue(ValueName, BestPerformance, RegistryValueKind.DWord);
            log($"{Name}: visual effects set to best performance (sign out/in or reboot to fully apply).");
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
            var value = int.TryParse(original, out var parsed) ? parsed : LetWindowsDecide;

            using var key = Registry.CurrentUser.CreateSubKey(KeyPath);
            key.SetValue(ValueName, value, RegistryValueKind.DWord);
            log($"{Name}: restored visual effects setting (sign out/in or reboot to fully apply).");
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
            return key?.GetValue(ValueName) is int value && value == BestPerformance;
        }
        catch
        {
            return false;
        }
    }
}
