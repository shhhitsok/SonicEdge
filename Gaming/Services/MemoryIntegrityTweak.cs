using Microsoft.Win32;

namespace SonicEdge.Gaming.Services;

/// <summary>
/// Disables Memory Integrity (VBS/HVCI). This is a genuine security
/// trade-off: it removes hypervisor-enforced kernel code integrity in
/// exchange for a small performance gain, and some strict anti-cheat
/// systems (Riot Vanguard, some EAC titles) may complain when it is off.
/// Requires a reboot either way.
/// </summary>
public class MemoryIntegrityTweak : ITweak
{
    private const string KeyPath = @"SYSTEM\CurrentControlSet\Control\DeviceGuard\Scenarios\HypervisorEnforcedCodeIntegrity";
    private const string ValueName = "Enabled";

    public string Id => "memory-integrity";
    public string Name => "Disable Memory Integrity (VBS/HVCI)";
    public string Description => "Security trade-off: turns off hypervisor-enforced code integrity. May trip strict anti-cheat (Vanguard, EAC). Reboot required.";
    public string Category => TweakCategories.Advanced;
    public bool IsRisky => true;
    public bool RequiresReboot => true;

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
            log($"{Name}: Memory Integrity disabled. REBOOT REQUIRED for this to take effect.");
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

            using var key = Registry.LocalMachine.CreateSubKey(KeyPath);
            if (original is null)
            {
                // The value did not exist in the baseline — remove it again.
                key.DeleteValue(ValueName, throwOnMissingValue: false);
                log($"{Name}: Memory Integrity setting removed (back to Windows default). REBOOT REQUIRED.");
            }
            else
            {
                var value = int.TryParse(original, out var parsed) ? parsed : 1;
                key.SetValue(ValueName, value, RegistryValueKind.DWord);
                log($"{Name}: Memory Integrity restored to its original setting. REBOOT REQUIRED.");
            }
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
