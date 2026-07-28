using Microsoft.Win32;

namespace SonicEdge.Gaming.Services;

/// <summary>
/// Disables Windows Error Reporting — no more crash-dump collection and
/// upload churn after an app crashes. Trade-off: Microsoft/app vendors stop
/// receiving your crash reports, which can help them fix bugs.
/// </summary>
public class ErrorReportingTweak : ITweak
{
    private const string KeyPath = @"SOFTWARE\Microsoft\Windows\Windows Error Reporting";
    private const string ValueName = "Disabled";

    public string Id => "error-reporting";
    public string Name => "Disable Windows Error Reporting";
    public string Description => "No crash-dump collection and upload after app crashes. Trade-off: your crash reports stop reaching developers.";
    public string Category => TweakCategories.Services;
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
            log($"{Name}: Windows Error Reporting disabled.");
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
            log($"{Name}: Windows Error Reporting restored.");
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
