using Microsoft.Win32;

namespace SonicEdge.Gaming.Services;

/// <summary>
/// Disables the Windows 11 taskbar Widgets board and the Windows 10
/// "News and Interests" feed via their respective policies. Both feed an
/// Edge WebView process in the background for content most people never open.
/// </summary>
public class WidgetsTweak : ITweak
{
    private const string DshKeyPath = @"SOFTWARE\Policies\Microsoft\Dsh";
    private const string AllowNewsAndInterests = "AllowNewsAndInterests";
    private const string FeedsKeyPath = @"SOFTWARE\Policies\Microsoft\Windows\Windows Feeds";
    private const string EnableFeeds = "EnableFeeds";

    public string Id => "widgets";
    public string Name => "Disable Widgets / News and Interests";
    public string Description => "Removes the taskbar widgets board (Win11) / news feed (Win10) and its background WebView process. Sign out/in to fully apply.";
    public string Category => TweakCategories.Extras;
    public bool IsRisky => false;
    public bool RequiresReboot => false;

    public Dictionary<string, string?> CaptureCurrentState()
    {
        using var dshKey = Registry.LocalMachine.OpenSubKey(DshKeyPath);
        using var feedsKey = Registry.LocalMachine.OpenSubKey(FeedsKeyPath);
        return new Dictionary<string, string?>
        {
            [AllowNewsAndInterests] = dshKey?.GetValue(AllowNewsAndInterests)?.ToString(),
            [EnableFeeds] = feedsKey?.GetValue(EnableFeeds)?.ToString(),
        };
    }

    public void Apply(Action<string> log)
    {
        try
        {
            using (var dshKey = Registry.LocalMachine.CreateSubKey(DshKeyPath))
            {
                dshKey.SetValue(AllowNewsAndInterests, 0, RegistryValueKind.DWord);
            }
            using (var feedsKey = Registry.LocalMachine.CreateSubKey(FeedsKeyPath))
            {
                feedsKey.SetValue(EnableFeeds, 0, RegistryValueKind.DWord);
            }
            log($"{Name}: widgets/news feed disabled by policy (sign out/in to fully apply).");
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
            RegistryValueRestorer.RestoreDword(Registry.LocalMachine, DshKeyPath, AllowNewsAndInterests,
                originalValues.GetValueOrDefault(AllowNewsAndInterests));
            RegistryValueRestorer.RestoreDword(Registry.LocalMachine, FeedsKeyPath, EnableFeeds,
                originalValues.GetValueOrDefault(EnableFeeds));
            log($"{Name}: widgets/news feed policy restored (sign out/in to fully apply).");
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
            using var dshKey = Registry.LocalMachine.OpenSubKey(DshKeyPath);
            return dshKey?.GetValue(AllowNewsAndInterests) is int value && value == 0;
        }
        catch
        {
            return false;
        }
    }
}
