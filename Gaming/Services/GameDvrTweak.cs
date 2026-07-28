using Microsoft.Win32;

namespace SonicEdge.Gaming.Services;

/// <summary>
/// Turns off Xbox Game Bar's background gameplay recording (Game DVR).
/// The rolling capture buffer costs FPS and disk I/O even when you never
/// press record.
/// </summary>
public class GameDvrTweak : ITweak
{
    private const string GameConfigStorePath = @"System\GameConfigStore";
    private const string GameDvrEnabled = "GameDVR_Enabled";
    private const string GameDvrKeyPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\GameDVR";
    private const string AppCaptureEnabled = "AppCaptureEnabled";

    public string Id => "game-dvr";
    public string Name => "Disable Game DVR background recording";
    public string Description => "Stops Xbox Game Bar's rolling capture buffer — a real FPS and disk I/O cost even when you never record.";
    public string Category => TweakCategories.Gaming;
    public bool IsRisky => false;
    public bool RequiresReboot => false;

    public Dictionary<string, string?> CaptureCurrentState()
    {
        using var configKey = Registry.CurrentUser.OpenSubKey(GameConfigStorePath);
        using var dvrKey = Registry.CurrentUser.OpenSubKey(GameDvrKeyPath);
        return new Dictionary<string, string?>
        {
            [GameDvrEnabled] = configKey?.GetValue(GameDvrEnabled)?.ToString(),
            [AppCaptureEnabled] = dvrKey?.GetValue(AppCaptureEnabled)?.ToString(),
        };
    }

    public void Apply(Action<string> log)
    {
        try
        {
            using (var configKey = Registry.CurrentUser.CreateSubKey(GameConfigStorePath))
            {
                configKey.SetValue(GameDvrEnabled, 0, RegistryValueKind.DWord);
            }
            using (var dvrKey = Registry.CurrentUser.CreateSubKey(GameDvrKeyPath))
            {
                dvrKey.SetValue(AppCaptureEnabled, 0, RegistryValueKind.DWord);
            }
            log($"{Name}: Game DVR background recording disabled.");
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
            RegistryValueRestorer.RestoreDword(Registry.CurrentUser, GameConfigStorePath, GameDvrEnabled,
                originalValues.GetValueOrDefault(GameDvrEnabled));
            RegistryValueRestorer.RestoreDword(Registry.CurrentUser, GameDvrKeyPath, AppCaptureEnabled,
                originalValues.GetValueOrDefault(AppCaptureEnabled));
            log($"{Name}: Game DVR settings restored.");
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
            using var configKey = Registry.CurrentUser.OpenSubKey(GameConfigStorePath);
            return configKey?.GetValue(GameDvrEnabled) is int value && value == 0;
        }
        catch
        {
            return false;
        }
    }
}
