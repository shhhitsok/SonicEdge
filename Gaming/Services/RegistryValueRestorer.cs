using Microsoft.Win32;

namespace SonicEdge.Gaming.Services;

/// <summary>
/// Shared revert helper: restores a DWORD registry value to its captured
/// baseline, deleting it when the baseline says it never existed (null).
/// </summary>
public static class RegistryValueRestorer
{
    public static void RestoreDword(RegistryKey hive, string keyPath, string valueName, string? original)
    {
        using var key = hive.CreateSubKey(keyPath);
        if (original is null)
        {
            key.DeleteValue(valueName, throwOnMissingValue: false);
        }
        else if (int.TryParse(original, out var parsed))
        {
            key.SetValue(valueName, parsed, RegistryValueKind.DWord);
        }
    }
}
