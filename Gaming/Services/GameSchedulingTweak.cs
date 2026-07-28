using Microsoft.Win32;

namespace SonicEdge.Gaming.Services;

/// <summary>
/// Raises the multimedia class scheduler priority for the "Games" task so
/// game threads win CPU scheduling against background work.
/// </summary>
public class GameSchedulingTweak : ITweak
{
    private const string KeyPath = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games";
    private const string SchedulingCategory = "Scheduling Category";
    private const string SfioPriority = "SFIO Priority";

    public string Id => "game-scheduling";
    public string Name => "Raise game scheduling priority";
    public string Description => "Sets the multimedia scheduler's Games task to High CPU and storage I/O priority.";
    public string Category => TweakCategories.Gaming;
    public bool IsRisky => false;
    public bool RequiresReboot => false;

    public Dictionary<string, string?> CaptureCurrentState()
    {
        using var key = Registry.LocalMachine.OpenSubKey(KeyPath);
        return new Dictionary<string, string?>
        {
            [SchedulingCategory] = key?.GetValue(SchedulingCategory)?.ToString(),
            [SfioPriority] = key?.GetValue(SfioPriority)?.ToString(),
        };
    }

    public void Apply(Action<string> log)
    {
        try
        {
            using var key = Registry.LocalMachine.CreateSubKey(KeyPath);
            key.SetValue(SchedulingCategory, "High", RegistryValueKind.String);
            key.SetValue(SfioPriority, "High", RegistryValueKind.String);
            log($"{Name}: Games task set to High scheduling and High SFIO priority.");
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
            using var key = Registry.LocalMachine.CreateSubKey(KeyPath);
            key.SetValue(SchedulingCategory,
                originalValues.GetValueOrDefault(SchedulingCategory) ?? "Medium",
                RegistryValueKind.String);
            key.SetValue(SfioPriority,
                originalValues.GetValueOrDefault(SfioPriority) ?? "Normal",
                RegistryValueKind.String);
            log($"{Name}: restored original scheduling priorities.");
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
            return string.Equals(key?.GetValue(SchedulingCategory)?.ToString(), "High", StringComparison.OrdinalIgnoreCase)
                && string.Equals(key?.GetValue(SfioPriority)?.ToString(), "High", StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }
}
