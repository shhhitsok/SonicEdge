using Microsoft.Win32;

namespace SonicEdge.Gaming.Services;

/// <summary>
/// Stops Delivery Optimization from uploading Windows Update bits to other
/// PCs over your connection (DODownloadMode=0 = plain HTTP, no peering).
/// Saves upload bandwidth — useful for online game latency consistency.
/// </summary>
public class DeliveryOptimizationTweak : ITweak
{
    private const string KeyPath = @"SOFTWARE\Policies\Microsoft\Windows\DeliveryOptimization";
    private const string ValueName = "DODownloadMode";

    public string Id => "delivery-optimization";
    public string Name => "Disable update peer-to-peer sharing";
    public string Description => "Windows stops uploading update files to other PCs over your internet connection. Updates still download normally.";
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
            key.SetValue(ValueName, 0, RegistryValueKind.DWord);
            log($"{Name}: update peer-to-peer sharing disabled (HTTP-only downloads).");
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
            log($"{Name}: Delivery Optimization policy restored.");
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
            return key?.GetValue(ValueName) is int value && value == 0;
        }
        catch
        {
            return false;
        }
    }
}
