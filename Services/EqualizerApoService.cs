using System.Diagnostics;
using System.IO;
using System.Text;
using Microsoft.Win32;
using SonicEdge.Models;

namespace SonicEdge.Services;

public sealed class ApoStatus
{
    public bool Installed { get; init; }
    public string? InstallPath { get; init; }
    public string? ConfigDir { get; init; }
}

/// <summary>
/// Detects Equalizer APO and writes SonicEdge's settings into its config —
/// non-destructively, via a dedicated include file so any hand-written config
/// the user already has is preserved. Equalizer APO reloads config live.
/// </summary>
public sealed class EqualizerApoService
{
    public const string DownloadUrl = "https://sourceforge.net/projects/equalizerapo/";
    private const string IncludeFileName = "sonicedge.txt";
    private const string IncludeLine = "Include: sonicedge.txt";
    private const string IncludeMarker = "# --- SonicEdge (managed) ---";

    private static readonly UTF8Encoding Utf8NoBom = new(false);

    public ApoStatus Status { get; private set; } = new() { Installed = false };

    public ApoStatus Refresh()
    {
        var path = FindInstallPath();
        if (path is null || !Directory.Exists(Path.Combine(path, "config")))
        {
            Status = new ApoStatus { Installed = false };
            return Status;
        }

        Status = new ApoStatus
        {
            Installed = true,
            InstallPath = path,
            ConfigDir = Path.Combine(path, "config"),
        };
        return Status;
    }

    private static string? FindInstallPath()
    {
        foreach (var view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
        {
            try
            {
                using var baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view);
                using var key = baseKey.OpenSubKey(@"SOFTWARE\EqualizerAPO");
                if (key?.GetValue("InstallPath") is string p && Directory.Exists(p))
                    return p.TrimEnd('\\');
            }
            catch { /* try next view */ }
        }

        var fallback = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "EqualizerAPO");
        return Directory.Exists(fallback) ? fallback : null;
    }

    /// <summary>Writes the given config text. Returns null on success, or an error message.</summary>
    public string? Apply(string configText)
    {
        if (!Status.Installed || Status.ConfigDir is null)
            return "Equalizer APO is not installed.";

        try
        {
            EnsureRootIncludesUs(Status.ConfigDir);
            var target = Path.Combine(Status.ConfigDir, IncludeFileName);
            File.WriteAllText(target, configText, Utf8NoBom);
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return "Access denied writing to Equalizer APO's config. Run SonicEdge as Administrator.";
        }
        catch (Exception ex)
        {
            return $"Could not write config: {ex.Message}";
        }
    }

    /// <summary>Adds our Include line to config.txt exactly once, keeping existing content.</summary>
    private static void EnsureRootIncludesUs(string configDir)
    {
        var root = Path.Combine(configDir, "config.txt");
        var lines = File.Exists(root)
            ? File.ReadAllLines(root).ToList()
            : new List<string>();

        bool alreadyIncluded = lines.Any(l =>
            l.Replace(" ", "").Contains("Include:sonicedge.txt", StringComparison.OrdinalIgnoreCase));

        if (alreadyIncluded) return;

        if (lines.Count > 0 && lines[^1].Trim().Length > 0)
            lines.Add("");
        lines.Add(IncludeMarker);
        lines.Add(IncludeLine);
        File.WriteAllLines(root, lines, Utf8NoBom);
    }

    public void OpenConfigFolder()
    {
        if (Status.ConfigDir is null || !Directory.Exists(Status.ConfigDir)) return;
        Process.Start(new ProcessStartInfo { FileName = Status.ConfigDir, UseShellExecute = true });
    }

    public static void OpenDownloadPage() =>
        Process.Start(new ProcessStartInfo { FileName = DownloadUrl, UseShellExecute = true });
}
