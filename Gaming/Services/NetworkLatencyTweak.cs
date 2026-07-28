using Microsoft.Win32;

namespace SonicEdge.Gaming.Services;

/// <summary>
/// Disables Nagle's algorithm and delayed ACKs on every network interface
/// (TcpAckFrequency=1, TCPNoDelay=1). Windows has no such values by default,
/// so revert deletes them unless the baseline captured an existing value.
/// Backup keys are "{interfaceKeyName}::{valueName}".
/// </summary>
public class NetworkLatencyTweak : ITweak
{
    private const string InterfacesKeyPath = @"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces";
    private const string TcpAckFrequency = "TcpAckFrequency";
    private const string TcpNoDelay = "TCPNoDelay";
    private const string KeySeparator = "::";

    public string Id => "network-latency";
    public string Name => "Network latency tweak (disable Nagle's algorithm)";
    public string Description => "Sets TcpAckFrequency=1 and TCPNoDelay=1 on every network interface to cut small-packet latency.";
    public string Category => TweakCategories.Gaming;
    public bool IsRisky => false;
    public bool RequiresReboot => false;

    public Dictionary<string, string?> CaptureCurrentState()
    {
        var state = new Dictionary<string, string?>();
        using var interfaces = Registry.LocalMachine.OpenSubKey(InterfacesKeyPath);
        if (interfaces is null)
        {
            return state;
        }

        foreach (var interfaceName in interfaces.GetSubKeyNames())
        {
            using var interfaceKey = interfaces.OpenSubKey(interfaceName);
            state[$"{interfaceName}{KeySeparator}{TcpAckFrequency}"] = interfaceKey?.GetValue(TcpAckFrequency)?.ToString();
            state[$"{interfaceName}{KeySeparator}{TcpNoDelay}"] = interfaceKey?.GetValue(TcpNoDelay)?.ToString();
        }
        return state;
    }

    public void Apply(Action<string> log)
    {
        var updated = 0;
        var failed = 0;

        try
        {
            using var interfaces = Registry.LocalMachine.OpenSubKey(InterfacesKeyPath);
            if (interfaces is null)
            {
                log($"{Name}: TCP/IP interfaces key not found, nothing to do.");
                return;
            }

            foreach (var interfaceName in interfaces.GetSubKeyNames())
            {
                try
                {
                    using var interfaceKey = interfaces.OpenSubKey(interfaceName, writable: true);
                    if (interfaceKey is null)
                    {
                        failed++;
                        continue;
                    }
                    interfaceKey.SetValue(TcpAckFrequency, 1, RegistryValueKind.DWord);
                    interfaceKey.SetValue(TcpNoDelay, 1, RegistryValueKind.DWord);
                    updated++;
                }
                catch (Exception ex)
                {
                    failed++;
                    log($"{Name}: interface {interfaceName} skipped — {ex.Message}");
                }
            }

            log($"{Name}: Nagle's algorithm disabled on {updated} interface(s)" +
                (failed > 0 ? $", {failed} failed." : ".") +
                " Active connections pick this up after a reboot.");
        }
        catch (Exception ex)
        {
            log($"{Name}: failed to apply — {ex.Message}");
        }
    }

    public void Revert(Dictionary<string, string?> originalValues, Action<string> log)
    {
        var restored = 0;

        try
        {
            using var interfaces = Registry.LocalMachine.OpenSubKey(InterfacesKeyPath, writable: true);
            if (interfaces is null)
            {
                log($"{Name}: TCP/IP interfaces key not found, nothing to do.");
                return;
            }

            // Walk the live interfaces so adapters added after the baseline get cleaned up too.
            foreach (var interfaceName in interfaces.GetSubKeyNames())
            {
                try
                {
                    using var interfaceKey = interfaces.OpenSubKey(interfaceName, writable: true);
                    if (interfaceKey is null)
                    {
                        continue;
                    }
                    RestoreValue(interfaceKey, TcpAckFrequency,
                        originalValues.GetValueOrDefault($"{interfaceName}{KeySeparator}{TcpAckFrequency}"));
                    RestoreValue(interfaceKey, TcpNoDelay,
                        originalValues.GetValueOrDefault($"{interfaceName}{KeySeparator}{TcpNoDelay}"));
                    restored++;
                }
                catch (Exception ex)
                {
                    log($"{Name}: interface {interfaceName} skipped — {ex.Message}");
                }
            }

            log($"{Name}: original TCP settings restored on {restored} interface(s). Takes effect after a reboot.");
        }
        catch (Exception ex)
        {
            log($"{Name}: failed to revert — {ex.Message}");
        }
    }

    private static void RestoreValue(RegistryKey interfaceKey, string valueName, string? original)
    {
        if (original is null)
        {
            interfaceKey.DeleteValue(valueName, throwOnMissingValue: false);
        }
        else if (int.TryParse(original, out var parsed))
        {
            interfaceKey.SetValue(valueName, parsed, RegistryValueKind.DWord);
        }
    }

    public bool IsApplied()
    {
        try
        {
            using var interfaces = Registry.LocalMachine.OpenSubKey(InterfacesKeyPath);
            if (interfaces is null)
            {
                return false;
            }

            var interfaceNames = interfaces.GetSubKeyNames();
            if (interfaceNames.Length == 0)
            {
                return false;
            }

            foreach (var interfaceName in interfaceNames)
            {
                using var interfaceKey = interfaces.OpenSubKey(interfaceName);
                if (interfaceKey?.GetValue(TcpAckFrequency) is not int ack || ack != 1 ||
                    interfaceKey.GetValue(TcpNoDelay) is not int noDelay || noDelay != 1)
                {
                    return false;
                }
            }
            return true;
        }
        catch
        {
            return false;
        }
    }
}
