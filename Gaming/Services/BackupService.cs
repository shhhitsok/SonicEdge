using System.IO;
using System.Text.Json;

namespace SonicEdge.Gaming.Services;

/// <summary>
/// Persists the original value of every setting the app changes to
/// %USERPROFILE%\GameModeSwitcher\backup.json. The backup is written exactly
/// once — the first snapshot is the user's true "normal" baseline, and
/// Revert always returns to it. It is deliberately never overwritten or
/// deleted by later Apply/Revert cycles.
/// </summary>
public class BackupService
{
    private static readonly JsonSerializerOptions SerializerOptions = new() { WriteIndented = true };

    public string BackupDirectory { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "GameModeSwitcher");

    public string BackupFilePath => Path.Combine(BackupDirectory, "backup.json");

    public bool BackupExists => File.Exists(BackupFilePath);

    /// <summary>
    /// Captures the current state of every tweak into backup.json, unless a
    /// backup already exists. When a backup exists but new tweaks have been
    /// added to the app since it was written, their baseline is captured and
    /// merged in — existing entries are never overwritten. Returns true if a
    /// backup is available afterwards.
    /// </summary>
    public bool EnsureBackup(IEnumerable<ITweak> tweaks, Action<string> log)
    {
        if (BackupExists)
        {
            AugmentBackupWithNewTweaks(tweaks, log);
            return true;
        }

        try
        {
            var snapshot = new Dictionary<string, Dictionary<string, string?>>();
            foreach (var tweak in tweaks)
            {
                try
                {
                    snapshot[tweak.Id] = tweak.CaptureCurrentState();
                }
                catch (Exception ex)
                {
                    log($"Backup: could not capture current state of '{tweak.Name}' — {ex.Message}");
                    snapshot[tweak.Id] = new Dictionary<string, string?>();
                }
            }

            Directory.CreateDirectory(BackupDirectory);
            File.WriteAllText(BackupFilePath, JsonSerializer.Serialize(snapshot, SerializerOptions));
            log($"Baseline backup of current settings saved to {BackupFilePath}.");
            return true;
        }
        catch (Exception ex)
        {
            log($"Backup: FAILED to write backup file — {ex.Message}");
            return false;
        }
    }

    /// <summary>Adds baseline entries for tweaks that were not part of the original snapshot.</summary>
    private void AugmentBackupWithNewTweaks(IEnumerable<ITweak> tweaks, Action<string> log)
    {
        var snapshot = Load(log);
        if (snapshot is null)
        {
            log("Baseline backup exists but could not be read — leaving it untouched.");
            return;
        }

        var added = 0;
        foreach (var tweak in tweaks)
        {
            if (snapshot.ContainsKey(tweak.Id))
            {
                continue;
            }
            try
            {
                snapshot[tweak.Id] = tweak.CaptureCurrentState();
                added++;
            }
            catch (Exception ex)
            {
                log($"Backup: could not capture current state of '{tweak.Name}' — {ex.Message}");
                snapshot[tweak.Id] = new Dictionary<string, string?>();
            }
        }

        if (added == 0)
        {
            log("Baseline backup already exists — keeping the original snapshot.");
            return;
        }

        try
        {
            File.WriteAllText(BackupFilePath, JsonSerializer.Serialize(snapshot, SerializerOptions));
            log($"Baseline backup extended with {added} newly added tweak(s); original entries kept unchanged.");
        }
        catch (Exception ex)
        {
            log($"Backup: FAILED to update backup file — {ex.Message}");
        }
    }

    /// <summary>Loads the baseline snapshot, or null if none exists or it is unreadable.</summary>
    public Dictionary<string, Dictionary<string, string?>>? Load(Action<string> log)
    {
        if (!BackupExists)
        {
            return null;
        }

        try
        {
            var json = File.ReadAllText(BackupFilePath);
            return JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, string?>>>(json);
        }
        catch (Exception ex)
        {
            log($"Backup: could not read {BackupFilePath} — {ex.Message}");
            return null;
        }
    }
}
