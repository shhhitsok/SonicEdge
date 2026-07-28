using Microsoft.Win32;

namespace SonicEdge.Gaming.Services;

/// <summary>
/// Makes Start-menu search local-only: no Bing web suggestions on every
/// keystroke. Covers both the Windows 11 policy and the legacy Windows 10 value.
/// </summary>
public class BingSearchTweak : ITweak
{
    private const string ExplorerPolicyPath = @"SOFTWARE\Policies\Microsoft\Windows\Explorer";
    private const string DisableSearchBoxSuggestions = "DisableSearchBoxSuggestions";
    private const string SearchKeyPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Search";
    private const string BingSearchEnabled = "BingSearchEnabled";

    public string Id => "bing-search";
    public string Name => "Disable Bing web search in Start menu";
    public string Description => "Start-menu search stays local — no web requests per keystroke, faster results. Sign out/in to fully apply.";
    public string Category => TweakCategories.Extras;
    public bool IsRisky => false;
    public bool RequiresReboot => false;

    public Dictionary<string, string?> CaptureCurrentState()
    {
        using var policyKey = Registry.CurrentUser.OpenSubKey(ExplorerPolicyPath);
        using var searchKey = Registry.CurrentUser.OpenSubKey(SearchKeyPath);
        return new Dictionary<string, string?>
        {
            [DisableSearchBoxSuggestions] = policyKey?.GetValue(DisableSearchBoxSuggestions)?.ToString(),
            [BingSearchEnabled] = searchKey?.GetValue(BingSearchEnabled)?.ToString(),
        };
    }

    public void Apply(Action<string> log)
    {
        try
        {
            using (var policyKey = Registry.CurrentUser.CreateSubKey(ExplorerPolicyPath))
            {
                policyKey.SetValue(DisableSearchBoxSuggestions, 1, RegistryValueKind.DWord);
            }
            using (var searchKey = Registry.CurrentUser.CreateSubKey(SearchKeyPath))
            {
                searchKey.SetValue(BingSearchEnabled, 0, RegistryValueKind.DWord);
            }
            log($"{Name}: Start-menu search is now local-only (sign out/in to fully apply).");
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
            RegistryValueRestorer.RestoreDword(Registry.CurrentUser, ExplorerPolicyPath, DisableSearchBoxSuggestions,
                originalValues.GetValueOrDefault(DisableSearchBoxSuggestions));
            RegistryValueRestorer.RestoreDword(Registry.CurrentUser, SearchKeyPath, BingSearchEnabled,
                originalValues.GetValueOrDefault(BingSearchEnabled));
            log($"{Name}: web search suggestions restored (sign out/in to fully apply).");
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
            using var policyKey = Registry.CurrentUser.OpenSubKey(ExplorerPolicyPath);
            return policyKey?.GetValue(DisableSearchBoxSuggestions) is int value && value == 1;
        }
        catch
        {
            return false;
        }
    }
}
