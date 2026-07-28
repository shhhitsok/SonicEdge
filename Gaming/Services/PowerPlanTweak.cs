using System.Text.RegularExpressions;

namespace SonicEdge.Gaming.Services;

/// <summary>
/// Switches the active power plan to Ultimate Performance (duplicating the
/// hidden built-in scheme when needed) and reverts to whatever plan was
/// active when the baseline was captured.
/// </summary>
public partial class PowerPlanTweak : ITweak
{
    private const string UltimatePerformanceGuid = "e9a42b02-d5df-448d-aa00-03f14749eb61";
    private const string BalancedGuid = "381b4222-f694-41f0-9685-ff5bb260df2e";
    private const string OriginalSchemeKey = "ActiveSchemeGuid";

    public string Id => "power-plan";
    public string Name => "Ultimate Performance power plan";
    public string Description => "Activates the hidden Ultimate Performance power plan for maximum sustained clocks.";
    public string Category => TweakCategories.Gaming;
    public bool IsRisky => false;
    public bool RequiresReboot => false;

    [GeneratedRegex(@"[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}")]
    private static partial Regex GuidRegex();

    public Dictionary<string, string?> CaptureCurrentState()
    {
        return new Dictionary<string, string?>
        {
            [OriginalSchemeKey] = GetActiveSchemeGuid(),
        };
    }

    public void Apply(Action<string> log)
    {
        try
        {
            var targetGuid = FindExistingUltimateScheme();

            if (targetGuid is null)
            {
                var (exitCode, output) = PowerCfg.Run($"-duplicatescheme {UltimatePerformanceGuid}");
                if (exitCode == 0)
                {
                    targetGuid = GuidRegex().Match(output).Value;
                }

                if (string.IsNullOrEmpty(targetGuid))
                {
                    log($"{Name}: could not create the Ultimate Performance scheme ({output.Trim()}).");
                    return;
                }
                log($"{Name}: duplicated hidden Ultimate Performance scheme as {targetGuid}.");
            }

            var (setExit, setOutput) = PowerCfg.Run($"-setactive {targetGuid}");
            if (setExit == 0)
            {
                log($"{Name}: Ultimate Performance plan is now active.");
            }
            else
            {
                log($"{Name}: failed to activate plan ({setOutput.Trim()}).");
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
            var originalGuid = originalValues.GetValueOrDefault(OriginalSchemeKey);
            if (string.IsNullOrEmpty(originalGuid))
            {
                originalGuid = BalancedGuid;
                log($"{Name}: no original plan recorded, falling back to Balanced.");
            }

            var (exitCode, output) = PowerCfg.Run($"-setactive {originalGuid}");
            if (exitCode != 0 && originalGuid != BalancedGuid)
            {
                log($"{Name}: original plan {originalGuid} no longer exists, activating Balanced instead.");
                (exitCode, output) = PowerCfg.Run($"-setactive {BalancedGuid}");
            }

            if (exitCode == 0)
            {
                log($"{Name}: restored previous power plan.");
            }
            else
            {
                log($"{Name}: failed to restore power plan ({output.Trim()}).");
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
            var (exitCode, output) = PowerCfg.Run("/getactivescheme");
            if (exitCode != 0)
            {
                return false;
            }
            return output.Contains("Ultimate Performance", StringComparison.OrdinalIgnoreCase)
                   || output.Contains(UltimatePerformanceGuid, StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    private static string? GetActiveSchemeGuid()
    {
        var (exitCode, output) = PowerCfg.Run("/getactivescheme");
        if (exitCode != 0)
        {
            return null;
        }
        var match = GuidRegex().Match(output);
        return match.Success ? match.Value : null;
    }

    /// <summary>Reuses an Ultimate Performance scheme from a previous Apply instead of piling up duplicates.</summary>
    private static string? FindExistingUltimateScheme()
    {
        var (exitCode, output) = PowerCfg.Run("/list");
        if (exitCode != 0)
        {
            return null;
        }

        foreach (var line in output.Split('\n'))
        {
            if (line.Contains("Ultimate Performance", StringComparison.OrdinalIgnoreCase))
            {
                var match = GuidRegex().Match(line);
                if (match.Success)
                {
                    return match.Value;
                }
            }
        }
        return null;
    }

}
