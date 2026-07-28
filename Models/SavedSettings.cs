namespace SonicEdge.Models;

/// <summary>Plain DTO persisted to disk so the app remembers the user's setup.</summary>
public sealed class SavedSettings
{
    public double[]? BandGains { get; set; }
    public double Preamp { get; set; }
    public bool MasterEnabled { get; set; } = true;

    public bool TamerEnabled { get; set; }
    public double TamerIntensity { get; set; } = 55;
    public bool FootstepBoost { get; set; }

    public bool SpatialEnabled { get; set; }
    public double SpatialWidth { get; set; } = 100;
    public double Crossfeed { get; set; }

    public string? PresetName { get; set; }
    public string? DeviceId { get; set; }

    public bool MicEnabled { get; set; }
    public string? MicId { get; set; }
    public double MicBoost { get; set; }
    public bool VoiceClarity { get; set; } = true;
    public bool NoiseSuppression { get; set; }

    public bool VoiceChangerEnabled { get; set; }
    public string VoiceEffect { get; set; } = "off";

    public int SelectedTabIndex { get; set; }
}
