using Microsoft.Win32;
using System.ServiceProcess;

namespace SonicEdge.Gaming.Services;

/// <summary>
/// Base for tweaks that disable a Windows service: sets the service's Start
/// mode to Disabled (4) in the registry and stops it, restoring the original
/// start mode (and restarting when it was automatic) on revert.
/// </summary>
public abstract class ServiceDisableTweak : ITweak
{
    private const string StartValueName = "Start";
    private const int StartAutomatic = 2;
    private const int StartDisabled = 4;

    protected abstract string ServiceName { get; }

    /// <summary>Start mode to fall back to on revert when no baseline was captured.</summary>
    protected virtual int DefaultStartMode => StartAutomatic;

    public abstract string Id { get; }
    public abstract string Name { get; }
    public abstract string Description { get; }
    public string Category => TweakCategories.Services;
    public bool IsRisky => false;
    public bool RequiresReboot => false;

    private string ServiceKeyPath => $@"SYSTEM\CurrentControlSet\Services\{ServiceName}";

    public virtual Dictionary<string, string?> CaptureCurrentState()
    {
        using var key = Registry.LocalMachine.OpenSubKey(ServiceKeyPath);
        return new Dictionary<string, string?>
        {
            [StartValueName] = key?.GetValue(StartValueName)?.ToString(),
        };
    }

    public virtual void Apply(Action<string> log)
    {
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(ServiceKeyPath, writable: true);
            if (key is null)
            {
                log($"{Name}: service '{ServiceName}' not found on this system — skipped.");
                return;
            }
            key.SetValue(StartValueName, StartDisabled, RegistryValueKind.DWord);
        }
        catch (Exception ex)
        {
            log($"{Name}: failed to disable service — {ex.Message}");
            return;
        }

        try
        {
            using var controller = new ServiceController(ServiceName);
            if (controller.Status == ServiceControllerStatus.Running)
            {
                controller.Stop();
                controller.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(20));
            }
            log($"{Name}: service '{ServiceName}' stopped and disabled.");
        }
        catch (System.ServiceProcess.TimeoutException)
        {
            log($"{Name}: service '{ServiceName}' disabled, but is slow to stop — it will stay off after the next reboot.");
        }
        catch (Exception ex)
        {
            log($"{Name}: service '{ServiceName}' disabled, but could not be stopped now ({ex.Message}). It will stay off after the next reboot.");
        }
    }

    public virtual void Revert(Dictionary<string, string?> originalValues, Action<string> log)
    {
        var original = originalValues.GetValueOrDefault(StartValueName);
        var startMode = int.TryParse(original, out var parsed) ? parsed : DefaultStartMode;

        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(ServiceKeyPath, writable: true);
            if (key is null)
            {
                log($"{Name}: service '{ServiceName}' not found on this system — skipped.");
                return;
            }
            key.SetValue(StartValueName, startMode, RegistryValueKind.DWord);
        }
        catch (Exception ex)
        {
            log($"{Name}: failed to restore service start mode — {ex.Message}");
            return;
        }

        if (startMode == StartAutomatic)
        {
            try
            {
                using var controller = new ServiceController(ServiceName);
                if (controller.Status != ServiceControllerStatus.Running)
                {
                    controller.Start();
                }
                log($"{Name}: service '{ServiceName}' re-enabled and started.");
                return;
            }
            catch (Exception ex)
            {
                log($"{Name}: service '{ServiceName}' re-enabled, but could not be started now ({ex.Message}). It will start on the next reboot.");
                return;
            }
        }
        log($"{Name}: service '{ServiceName}' start mode restored.");
    }

    public bool IsApplied()
    {
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(ServiceKeyPath);
            return key?.GetValue(StartValueName) is int value && value == StartDisabled;
        }
        catch
        {
            return false;
        }
    }
}
