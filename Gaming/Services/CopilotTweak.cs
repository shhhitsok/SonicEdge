using Microsoft.Win32;

namespace SonicEdge.Gaming.Services;

/// <summary>
/// Disables Windows Copilot via policy and hides its taskbar button — one
/// less preloaded process on builds that ship it.
/// </summary>
public class CopilotTweak : ITweak
{
    private const string PolicyKeyPath = @"SOFTWARE\Policies\Microsoft\Windows\WindowsCopilot";
    private const string TurnOffCopilot = "TurnOffWindowsCopilot";
    private const string AdvancedKeyPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Advanced";
    private const string ShowCopilotButton = "ShowCopilotButton";

    public string Id => "copilot";
    public string Name => "Disable Windows Copilot";
    public string Description => "Turns off Copilot and removes its taskbar button. Sign out/in to fully apply.";
    public string Category => TweakCategories.Extras;
    public bool IsRisky => false;
    public bool RequiresReboot => false;

    public Dictionary<string, string?> CaptureCurrentState()
    {
        using var policyKey = Registry.CurrentUser.OpenSubKey(PolicyKeyPath);
        using var advancedKey = Registry.CurrentUser.OpenSubKey(AdvancedKeyPath);
        return new Dictionary<string, string?>
        {
            [TurnOffCopilot] = policyKey?.GetValue(TurnOffCopilot)?.ToString(),
            [ShowCopilotButton] = advancedKey?.GetValue(ShowCopilotButton)?.ToString(),
        };
    }

    public void Apply(Action<string> log)
    {
        try
        {
            using (var policyKey = Registry.CurrentUser.CreateSubKey(PolicyKeyPath))
            {
                policyKey.SetValue(TurnOffCopilot, 1, RegistryValueKind.DWord);
            }
            using (var advancedKey = Registry.CurrentUser.CreateSubKey(AdvancedKeyPath))
            {
                advancedKey.SetValue(ShowCopilotButton, 0, RegistryValueKind.DWord);
            }
            log($"{Name}: Copilot disabled and taskbar button hidden (sign out/in to fully apply).");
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
            RegistryValueRestorer.RestoreDword(Registry.CurrentUser, PolicyKeyPath, TurnOffCopilot,
                originalValues.GetValueOrDefault(TurnOffCopilot));
            RegistryValueRestorer.RestoreDword(Registry.CurrentUser, AdvancedKeyPath, ShowCopilotButton,
                originalValues.GetValueOrDefault(ShowCopilotButton));
            log($"{Name}: Copilot settings restored (sign out/in to fully apply).");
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
            using var policyKey = Registry.CurrentUser.OpenSubKey(PolicyKeyPath);
            return policyKey?.GetValue(TurnOffCopilot) is int value && value == 1;
        }
        catch
        {
            return false;
        }
    }
}
