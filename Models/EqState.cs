using SonicEdge.Services;

namespace SonicEdge.Models;

/// <summary>An immutable snapshot of everything that shapes the generated config.</summary>
public sealed class EqState
{
    public required IReadOnlyList<EqBand> Bands { get; init; }
    public double Preamp { get; init; }
    public bool MasterEnabled { get; init; } = true;

    public bool TamerEnabled { get; init; }
    /// <summary>0..100 — how aggressively to tame loud, high-pitched transients (gunfire).</summary>
    public double TamerIntensity { get; init; }

    public bool FootstepBoost { get; init; }

    // ---- 3D / spatial audio ----
    public bool SpatialEnabled { get; init; }
    /// <summary>Stereo soundstage width: 0 = mono, 100 = natural, 200 = very wide.</summary>
    public double SpatialWidth { get; init; } = 100;
    /// <summary>0..100 — headphone crossfeed: blends a delayed, softened copy across channels.</summary>
    public double Crossfeed { get; init; }

    public AudioDevice? Device { get; init; }
}
