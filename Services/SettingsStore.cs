using System.IO;
using System.Text.Json;
using SonicEdge.Models;

namespace SonicEdge.Services;

/// <summary>Loads and saves user settings as JSON under %AppData%\SonicEdge.</summary>
public static class SettingsStore
{
    private static readonly string Dir =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SonicEdge");
    private static readonly string FilePath = Path.Combine(Dir, "settings.json");

    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    public static SavedSettings? Load()
    {
        try
        {
            if (!File.Exists(FilePath)) return null;
            return JsonSerializer.Deserialize<SavedSettings>(File.ReadAllText(FilePath));
        }
        catch
        {
            return null;   // corrupt or unreadable — start fresh
        }
    }

    public static void Save(SavedSettings settings)
    {
        try
        {
            Directory.CreateDirectory(Dir);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(settings, Options));
        }
        catch
        {
            // Persisting settings is best-effort; never crash over it.
        }
    }
}
