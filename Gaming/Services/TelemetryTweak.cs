using Microsoft.Win32;

namespace SonicEdge.Gaming.Services;

/// <summary>
/// Disables the DiagTrack telemetry service ("Connected User Experiences and
/// Telemetry") and sets the AllowTelemetry policy to its minimum. Constant
/// small background CPU/disk/network saved; Home editions treat the minimum
/// policy value as "Basic" but the service disable still applies.
/// </summary>
public class TelemetryTweak : ServiceDisableTweak
{
    private const string PolicyKeyPath = @"SOFTWARE\Policies\Microsoft\Windows\DataCollection";
    private const string AllowTelemetry = "AllowTelemetry";

    protected override string ServiceName => "DiagTrack";

    public override string Id => "telemetry";
    public override string Name => "Disable telemetry (DiagTrack)";
    public override string Description => "Stops the diagnostics collection/upload service and sets the telemetry policy to minimum. Small but constant background saving.";

    public override Dictionary<string, string?> CaptureCurrentState()
    {
        var state = base.CaptureCurrentState();
        using var policyKey = Registry.LocalMachine.OpenSubKey(PolicyKeyPath);
        state[AllowTelemetry] = policyKey?.GetValue(AllowTelemetry)?.ToString();
        return state;
    }

    public override void Apply(Action<string> log)
    {
        try
        {
            using var policyKey = Registry.LocalMachine.CreateSubKey(PolicyKeyPath);
            policyKey.SetValue(AllowTelemetry, 0, RegistryValueKind.DWord);
        }
        catch (Exception ex)
        {
            log($"{Name}: could not set telemetry policy — {ex.Message}");
        }
        base.Apply(log);
    }

    public override void Revert(Dictionary<string, string?> originalValues, Action<string> log)
    {
        try
        {
            RegistryValueRestorer.RestoreDword(Registry.LocalMachine, PolicyKeyPath, AllowTelemetry,
                originalValues.GetValueOrDefault(AllowTelemetry));
        }
        catch (Exception ex)
        {
            log($"{Name}: could not restore telemetry policy — {ex.Message}");
        }
        base.Revert(originalValues, log);
    }
}
