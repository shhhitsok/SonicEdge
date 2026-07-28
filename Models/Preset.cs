namespace SonicEdge.Models;

/// <summary>A named starting point: band gains (31 Hz .. 16 kHz) plus tamer/spatial defaults.</summary>
public sealed class Preset
{
    public required string Name { get; init; }
    public required string Description { get; init; }
    public required double[] Gains { get; init; }   // 10 values, one per band
    public double Preamp { get; init; }
    public bool TamerEnabled { get; init; }
    public double TamerIntensity { get; init; }
    public bool FootstepBoost { get; init; }

    public bool SpatialEnabled { get; init; }
    public double SpatialWidth { get; init; } = 100;
    public double Crossfeed { get; init; }

    public override string ToString() => Name;

    // Bands: 31, 62, 125, 250, 500, 1k, 2k, 4k, 8k, 16k
    public static readonly IReadOnlyList<Preset> All = new[]
    {
        new Preset
        {
            Name = "Flat",
            Description = "No coloring — a clean reference.",
            Gains = new double[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
        },
        new Preset
        {
            Name = "FPS Competitive",
            Description = "Footsteps forward, explosions and gunfire pulled back.",
            Gains = new double[] { -4, -3, -1, 2, 3, 3, 1, -3, -4, -5 },
            TamerEnabled = true,
            TamerIntensity = 60,
            FootstepBoost = true,
        },
        new Preset
        {
            Name = "Gunfire Tamer",
            Description = "Maximum ear protection — crushes high-pitched gunfire cracks.",
            Gains = new double[] { 0, 0, 0, 0, 0, 0, -2, -5, -7, -8 },
            TamerEnabled = true,
            TamerIntensity = 90,
        },
        new Preset
        {
            Name = "Immersive 3D",
            Description = "Wide, spacious soundstage with headphone crossfeed for depth.",
            Gains = new double[] { 3, 2, 1, 0, 0, 0, 1, 2, 2, 2 },
            TamerEnabled = true,
            TamerIntensity = 25,
            SpatialEnabled = true,
            SpatialWidth = 150,
            Crossfeed = 40,
        },
        new Preset
        {
            Name = "Warm",
            Description = "Softer highs for long sessions.",
            Gains = new double[] { 3, 2, 1, 0, 0, 0, -1, -2, -1, 0 },
            TamerEnabled = true,
            TamerIntensity = 20,
        },
        new Preset
        {
            Name = "Bass Boost",
            Description = "Weightier low end for immersion.",
            Gains = new double[] { 6, 5, 3, 1, 0, 0, 0, 0, 0, 0 },
        },
    };
}
