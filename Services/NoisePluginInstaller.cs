using System.IO;
using System.IO.Compression;
using System.Net.Http;

namespace SonicEdge.Services;

/// <summary>
/// Installs the free RNNoise "Noise Suppression for Voice" VST2 plugin (werman) so the
/// microphone section can do real background-noise removal through Equalizer APO. The
/// x64 VST2 dll is dropped into EQ APO's config folder and referenced with VSTPlugin.
/// </summary>
public static class NoisePluginInstaller
{
    private const string ZipUrl =
        "https://github.com/werman/noise-suppression-for-voice/releases/download/v1.10/win-rnnoise.zip";
    // The mono build — a microphone is a single channel.
    private const string ZipEntry = "win-rnnoise/vst/rnnoise_mono.dll";

    public const string DllName = "rnnoise_mono.dll";

    public static string DllPath(string configDir) => Path.Combine(configDir, DllName);

    public static bool IsInstalled(string configDir) => File.Exists(DllPath(configDir));

    /// <summary>Downloads the release zip and extracts the plugin. Returns null on success, else a message.</summary>
    public static async Task<string?> InstallAsync(string configDir, IProgress<string> progress, CancellationToken ct = default)
    {
        var tmpZip = Path.Combine(Path.GetTempPath(), "SonicEdge", "win-rnnoise.zip");

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(tmpZip)!);

            progress.Report("Downloading noise-removal plugin…");
            using (var http = new HttpClient { Timeout = TimeSpan.FromMinutes(5) })
            {
                http.DefaultRequestHeaders.UserAgent.ParseAdd("SonicEdge/1.0");
                using var resp = await http.GetAsync(ZipUrl, HttpCompletionOption.ResponseHeadersRead, ct);
                resp.EnsureSuccessStatusCode();

                long total = resp.Content.Headers.ContentLength ?? -1;
                long read = 0;
                var buffer = new byte[81920];

                await using var src = await resp.Content.ReadAsStreamAsync(ct);
                await using var dst = File.Create(tmpZip);
                int n;
                while ((n = await src.ReadAsync(buffer.AsMemory(0, buffer.Length), ct)) > 0)
                {
                    await dst.WriteAsync(buffer.AsMemory(0, n), ct);
                    read += n;
                    if (total > 0) progress.Report($"Downloading noise-removal plugin…  {read * 100 / total}%");
                }
            }

            progress.Report("Installing plugin…");
            using (var zip = ZipFile.OpenRead(tmpZip))
            {
                var entry = zip.GetEntry(ZipEntry)
                    ?? throw new FileNotFoundException($"'{ZipEntry}' was not in the download.");
                entry.ExtractToFile(DllPath(configDir), overwrite: true);
            }

            try { File.Delete(tmpZip); } catch { /* leftover temp is harmless */ }
            return null;
        }
        catch (OperationCanceledException)
        {
            return "Plugin install cancelled.";
        }
        catch (Exception ex)
        {
            return $"Could not install the noise-removal plugin: {ex.Message}";
        }
    }
}
