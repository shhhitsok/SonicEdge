using Microsoft.Win32;

namespace SonicEdge.Services;

/// <summary>
/// Enumerates active audio endpoints straight from the registry, so we don't need any
/// third-party audio library. These are the same devices Equalizer APO's Configurator
/// lists — render (output) and capture (microphone).
/// </summary>
public static class AudioDeviceService
{
    private const string RenderRoot =
        @"SOFTWARE\Microsoft\Windows\CurrentVersion\MMDevices\Audio\Render";
    private const string CaptureRoot =
        @"SOFTWARE\Microsoft\Windows\CurrentVersion\MMDevices\Audio\Capture";

    // PKEY_Device_FriendlyName  -> "Speakers (Realtek(R) Audio)"
    private const string FriendlyNameKey = "{a45c254e-df1c-4efd-8020-67d146a850e0},14";
    // PKEY_Device_DeviceDesc    -> "Speakers"
    private const string DeviceDescKey = "{a45c254e-df1c-4efd-8020-67d146a850e0},2";

    private const int DeviceStateActive = 1;

    public static List<AudioDevice> GetActiveOutputs() => GetActive(RenderRoot);

    public static List<AudioDevice> GetActiveInputs() => GetActive(CaptureRoot);

    private static List<AudioDevice> GetActive(string root)
    {
        var devices = new List<AudioDevice>();

        try
        {
            using var baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
            using var endpoints = baseKey.OpenSubKey(root);
            if (endpoints is null) return devices;

            foreach (var endpointId in endpoints.GetSubKeyNames())
            {
                using var endpoint = endpoints.OpenSubKey(endpointId);
                if (endpoint is null) continue;

                var state = endpoint.GetValue("DeviceState") as int? ?? 0;
                if (state != DeviceStateActive) continue;

                using var props = endpoint.OpenSubKey("Properties");
                var friendly = Clean(props?.GetValue(FriendlyNameKey) as string);
                var shortName = Clean(props?.GetValue(DeviceDescKey) as string);

                if (string.IsNullOrWhiteSpace(shortName))
                    shortName = friendly;
                if (string.IsNullOrWhiteSpace(friendly))
                    friendly = shortName;
                if (string.IsNullOrWhiteSpace(friendly))
                    continue;

                devices.Add(new AudioDevice
                {
                    Id = endpointId,
                    FriendlyName = friendly!,
                    ShortName = shortName!,
                });
            }
        }
        catch
        {
            // Registry layout can vary; a partial or empty list is fine.
        }

        return devices
            .OrderBy(d => d.FriendlyName, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    /// <summary>Registry friendly names can be MUI resource pointers ("@...dll,-123"); ignore those.</summary>
    private static string? Clean(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        return value.StartsWith('@') ? null : value.Trim();
    }
}
