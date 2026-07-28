using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;

namespace SonicEdge.Services;

public sealed class UpdateInfo
{
    public required Version Version { get; init; }
    public required string Tag { get; init; }
    public string? InstallerUrl { get; init; }
    public string HtmlUrl { get; init; } = "";
}

/// <summary>Checks the GitHub Releases API for a newer version and installs it.</summary>
public static class UpdateService
{
    private const string LatestApi = "https://api.github.com/repos/shhhitsok/SonicEdge/releases/latest";
    private const string AssetName = "SonicEdge-Setup.exe";

    public static Version CurrentVersion =>
        Normalize(Assembly.GetExecutingAssembly().GetName().Version ?? new Version(1, 0, 0));

    /// <summary>Returns the latest release, or null if there are none / GitHub is unreachable.</summary>
    public static async Task<UpdateInfo?> GetLatestAsync(CancellationToken ct = default)
    {
        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
            http.DefaultRequestHeaders.UserAgent.ParseAdd("SonicEdge-Updater");
            http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");

            using var resp = await http.GetAsync(LatestApi, ct);
            if (resp.StatusCode == HttpStatusCode.NotFound) return null;   // no releases yet
            if (!resp.IsSuccessStatusCode) return null;

            await using var stream = await resp.Content.ReadAsStreamAsync(ct);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
            var root = doc.RootElement;

            var tag = root.TryGetProperty("tag_name", out var t) ? t.GetString() ?? "" : "";
            if (!TryParseTag(tag, out var version)) return null;

            string? installer = null;
            if (root.TryGetProperty("assets", out var assets))
                foreach (var a in assets.EnumerateArray())
                    if (string.Equals(a.GetProperty("name").GetString(), AssetName, StringComparison.OrdinalIgnoreCase))
                        installer = a.GetProperty("browser_download_url").GetString();

            var html = root.TryGetProperty("html_url", out var h) ? h.GetString() ?? "" : "";
            return new UpdateInfo { Version = version, Tag = tag, InstallerUrl = installer, HtmlUrl = html };
        }
        catch
        {
            return null;
        }
    }

    public static bool IsNewer(UpdateInfo info) => info.Version > CurrentVersion;

    /// <summary>Downloads the installer and launches it. Caller should exit so files can be replaced.</summary>
    public static async Task<string?> DownloadAndRunAsync(string url, IProgress<string> progress, CancellationToken ct = default)
    {
        var file = Path.Combine(Path.GetTempPath(), "SonicEdge", "SonicEdge-Setup.exe");
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);

            progress.Report("Downloading update…");
            using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(10) };
            http.DefaultRequestHeaders.UserAgent.ParseAdd("SonicEdge-Updater");

            using var resp = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
            resp.EnsureSuccessStatusCode();

            long total = resp.Content.Headers.ContentLength ?? -1;
            long read = 0;
            var buffer = new byte[81920];

            await using (var src = await resp.Content.ReadAsStreamAsync(ct))
            await using (var dst = File.Create(file))
            {
                int n;
                while ((n = await src.ReadAsync(buffer.AsMemory(0, buffer.Length), ct)) > 0)
                {
                    await dst.WriteAsync(buffer.AsMemory(0, n), ct);
                    read += n;
                    if (total > 0) progress.Report($"Downloading update…  {read * 100 / total}%");
                }
            }

            using (var fs = File.OpenRead(file))
                if (fs.Length < 2 || fs.ReadByte() != 'M' || fs.ReadByte() != 'Z')
                {
                    File.Delete(file);
                    return "The update download was invalid. Try again later.";
                }

            progress.Report("Starting installer…");
            Process.Start(new ProcessStartInfo { FileName = file, UseShellExecute = true });
            return null;
        }
        catch (Exception ex)
        {
            return $"Update failed: {ex.Message}";
        }
    }

    private static bool TryParseTag(string tag, out Version version)
    {
        version = new Version(0, 0);
        var cleaned = tag.TrimStart('v', 'V');
        if (Version.TryParse(cleaned, out var parsed))
        {
            version = Normalize(parsed);
            return true;
        }
        return false;
    }

    private static Version Normalize(Version v) =>
        new(v.Major, Math.Max(0, v.Minor), Math.Max(0, v.Build));
}
