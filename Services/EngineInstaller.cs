using System.Diagnostics;
using System.IO;
using System.Net.Http;

namespace SonicEdge.Services;

/// <summary>
/// Fetches the official Equalizer APO installer and runs it, so the user never has
/// to visit a website or download anything by hand. SonicEdge already runs elevated,
/// so the installer inherits admin rights. Equalizer APO's own setup handles device
/// selection and the (unavoidable) reboot.
/// </summary>
public static class EngineInstaller
{
    // Equalizer APO x64 installer, from SourceForge's master mirror — the one host that
    // serves the raw binary to programmatic clients (the project's /download links return
    // an HTML interstitial instead). Bump the version here when a newer release ships.
    public const string InstallerUrl =
        "https://master.dl.sourceforge.net/project/equalizerapo/1.4.2/EqualizerAPO-x64-1.4.2.exe?viasf=1";

    public static string LocalInstallerPath =>
        Path.Combine(Path.GetTempPath(), "SonicEdge", "EqualizerAPO-setup.exe");

    /// <summary>Downloads and launches the engine installer. Returns null on success, else a message.</summary>
    public static async Task<string?> DownloadAndRunAsync(IProgress<string> progress, CancellationToken ct = default)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(LocalInstallerPath)!);

            progress.Report("Contacting the download server…");
            using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
            http.DefaultRequestHeaders.UserAgent.ParseAdd("SonicEdge/1.0");

            using var resp = await http.GetAsync(InstallerUrl, HttpCompletionOption.ResponseHeadersRead, ct);
            resp.EnsureSuccessStatusCode();

            long total = resp.Content.Headers.ContentLength ?? -1;
            long read = 0;
            var buffer = new byte[81920];

            await using (var src = await resp.Content.ReadAsStreamAsync(ct))
            await using (var dst = File.Create(LocalInstallerPath))
            {
                int n;
                while ((n = await src.ReadAsync(buffer.AsMemory(0, buffer.Length), ct)) > 0)
                {
                    await dst.WriteAsync(buffer.AsMemory(0, n), ct);
                    read += n;
                    progress.Report(total > 0
                        ? $"Downloading audio engine…  {read * 100 / total}%"
                        : $"Downloading audio engine…  {read / 1024 / 1024} MB");
                }
            }

            // Make sure we actually got an executable, not an HTML error/interstitial page.
            if (!LooksLikeExe(LocalInstallerPath))
            {
                File.Delete(LocalInstallerPath);
                return "The download didn't return a valid installer. Use \"Download manually\" instead.";
            }

            progress.Report("Starting the engine installer…");
            Process.Start(new ProcessStartInfo { FileName = LocalInstallerPath, UseShellExecute = true });
            return null;
        }
        catch (OperationCanceledException)
        {
            return "Install cancelled.";
        }
        catch (Exception ex)
        {
            return $"Automatic install failed: {ex.Message}  Use \"Download manually\" instead.";
        }
    }

    private static bool LooksLikeExe(string path)
    {
        using var fs = File.OpenRead(path);
        return fs.Length > 2 && fs.ReadByte() == 'M' && fs.ReadByte() == 'Z';
    }
}
