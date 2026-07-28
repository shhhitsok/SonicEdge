using Microsoft.Win32;

namespace SonicEdge.Gaming.Services;

/// <summary>
/// Stops Microsoft Edge from keeping "startup boost" and background-mode
/// processes resident when the browser is closed — frees RAM for people who
/// don't use Edge as their daily browser.
/// </summary>
public class EdgePreloadTweak : ITweak
{
    private const string KeyPath = @"SOFTWARE\Policies\Microsoft\Edge";
    private const string StartupBoostEnabled = "StartupBoostEnabled";
    private const string BackgroundModeEnabled = "BackgroundModeEnabled";

    public string Id => "edge-preload";
    public string Name => "Stop Edge preloading in the background";
    public string Description => "Edge no longer keeps startup-boost and background processes resident while closed. Edge itself still works normally.";
    public string Category => TweakCategories.Extras;
    public bool IsRisky => false;
    public bool RequiresReboot => false;

    public Dictionary<string, string?> CaptureCurrentState()
    {
        using var key = Registry.LocalMachine.OpenSubKey(KeyPath);
        return new Dictionary<string, string?>
        {
            [StartupBoostEnabled] = key?.GetValue(StartupBoostEnabled)?.ToString(),
            [BackgroundModeEnabled] = key?.GetValue(BackgroundModeEnabled)?.ToString(),
        };
    }

    public void Apply(Action<string> log)
    {
        try
        {
            using var key = Registry.LocalMachine.CreateSubKey(KeyPath);
            key.SetValue(StartupBoostEnabled, 0, RegistryValueKind.DWord);
            key.SetValue(BackgroundModeEnabled, 0, RegistryValueKind.DWord);
            log($"{Name}: Edge startup boost and background mode disabled (takes effect after Edge fully exits).");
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
            RegistryValueRestorer.RestoreDword(Registry.LocalMachine, KeyPath, StartupBoostEnabled,
                originalValues.GetValueOrDefault(StartupBoostEnabled));
            RegistryValueRestorer.RestoreDword(Registry.LocalMachine, KeyPath, BackgroundModeEnabled,
                originalValues.GetValueOrDefault(BackgroundModeEnabled));
            log($"{Name}: Edge preload policies restored.");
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
            return key?.GetValue(StartupBoostEnabled) is int boost && boost == 0
                && key.GetValue(BackgroundModeEnabled) is int background && background == 0;
        }
        catch
        {
            return false;
        }
    }
}
