namespace SonicEdge.Gaming.Services;

/// <summary>
/// Disables the "Microsoft Compatibility Appraiser" scheduled task
/// (CompatTelRunner.exe) — a common cause of surprise 100%-disk/CPU spikes
/// on idle machines. Managed via schtasks; the baseline records whether the
/// task was enabled.
/// </summary>
public class CompatAppraiserTweak : ITweak
{
    private const string TaskName = @"\Microsoft\Windows\Application Experience\Microsoft Compatibility Appraiser";
    private const string EnabledKey = "TaskEnabled";

    public string Id => "compat-appraiser";
    public string Name => "Disable Compatibility Appraiser task";
    public string Description => "Stops the scheduled CompatTelRunner.exe telemetry scan known for random disk/CPU spikes while idle.";
    public string Category => TweakCategories.Extras;
    public bool IsRisky => false;
    public bool RequiresReboot => false;

    public Dictionary<string, string?> CaptureCurrentState()
    {
        return new Dictionary<string, string?>
        {
            // "true"/"false", or null when the task doesn't exist on this build.
            [EnabledKey] = QueryTaskEnabled()?.ToString().ToLowerInvariant(),
        };
    }

    public void Apply(Action<string> log)
    {
        try
        {
            if (QueryTaskEnabled() is null)
            {
                log($"{Name}: task not present on this Windows build — skipped.");
                return;
            }
            var (exitCode, output) = SchTasks.Run($"/Change /TN \"{TaskName}\" /Disable");
            if (exitCode == 0)
            {
                log($"{Name}: Compatibility Appraiser task disabled.");
            }
            else
            {
                log($"{Name}: failed to disable task ({output.Trim()}).");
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
            var original = originalValues.GetValueOrDefault(EnabledKey);
            if (original is null)
            {
                log($"{Name}: task was not present in the baseline — nothing to restore.");
                return;
            }

            var enable = original == "true";
            var (exitCode, output) = SchTasks.Run($"/Change /TN \"{TaskName}\" /{(enable ? "Enable" : "Disable")}");
            if (exitCode == 0)
            {
                log($"{Name}: task restored to its original state ({(enable ? "enabled" : "disabled")}).");
            }
            else
            {
                log($"{Name}: failed to restore task ({output.Trim()}).");
            }
        }
        catch (Exception ex)
        {
            log($"{Name}: failed to revert — {ex.Message}");
        }
    }

    public bool IsApplied() => QueryTaskEnabled() == false;

    /// <summary>True/false = task enabled state; null = task doesn't exist.</summary>
    private static bool? QueryTaskEnabled()
    {
        try
        {
            var (exitCode, output) = SchTasks.Run($"/Query /TN \"{TaskName}\" /XML ONE");
            if (exitCode != 0)
            {
                return null;
            }
            // The task XML contains <Enabled>false</Enabled> when disabled;
            // an absent element means enabled (the schema default).
            return !output.Contains("<Enabled>false</Enabled>", StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return null;
        }
    }
}
