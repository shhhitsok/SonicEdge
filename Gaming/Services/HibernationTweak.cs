using Microsoft.Win32;

namespace SonicEdge.Gaming.Services;

/// <summary>
/// Turns off hibernation via powercfg. This deletes hiberfil.sys (frees
/// RAM-sized disk space) — it does not change runtime performance. Trade-off:
/// hibernate and Fast Startup become unavailable until reverted.
/// </summary>
public class HibernationTweak : ITweak
{
    private const string PowerKeyPath = @"SYSTEM\CurrentControlSet\Control\Power";
    private const string HibernateEnabled = "HibernateEnabled";

    public string Id => "hibernation";
    public string Name => "Disable hibernation (free disk space)";
    public string Description => "Deletes the RAM-sized hiberfil.sys file. Trade-off: hibernate and Fast Startup are unavailable while off. No performance impact.";
    public string Category => TweakCategories.Services;
    public bool IsRisky => false;
    public bool RequiresReboot => false;

    public Dictionary<string, string?> CaptureCurrentState()
    {
        using var key = Registry.LocalMachine.OpenSubKey(PowerKeyPath);
        return new Dictionary<string, string?>
        {
            [HibernateEnabled] = key?.GetValue(HibernateEnabled)?.ToString(),
        };
    }

    public void Apply(Action<string> log)
    {
        try
        {
            var (exitCode, output) = PowerCfg.Run("/hibernate off");
            if (exitCode == 0)
            {
                log($"{Name}: hibernation disabled, hiberfil.sys removed.");
            }
            else
            {
                log($"{Name}: failed to disable hibernation ({output.Trim()}).");
            }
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
            var original = originalValues.GetValueOrDefault(HibernateEnabled);
            // Default to re-enabling: hibernation is on by default in Windows.
            var wasEnabled = !int.TryParse(original, out var parsed) || parsed != 0;

            var (exitCode, output) = PowerCfg.Run(wasEnabled ? "/hibernate on" : "/hibernate off");
            if (exitCode == 0)
            {
                log($"{Name}: hibernation restored to its original state ({(wasEnabled ? "on" : "off")}).");
            }
            else
            {
                log($"{Name}: failed to restore hibernation ({output.Trim()}).");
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
            using var key = Registry.LocalMachine.OpenSubKey(PowerKeyPath);
            return key?.GetValue(HibernateEnabled) is int value && value == 0;
        }
        catch
        {
            return false;
        }
    }
}
