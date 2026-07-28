namespace SonicEdge.Services;

/// <summary>A Windows audio render (output) endpoint.</summary>
public sealed class AudioDevice
{
    public required string Id { get; init; }

    /// <summary>Full friendly name, e.g. "Speakers (Realtek(R) Audio)".</summary>
    public required string FriendlyName { get; init; }

    /// <summary>Short device name Equalizer APO matches against, e.g. "Speakers".</summary>
    public required string ShortName { get; init; }

    public bool IsDefault { get; init; }

    public override string ToString() => FriendlyName;
}
