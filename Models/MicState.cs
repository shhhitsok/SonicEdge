using SonicEdge.Services;

namespace SonicEdge.Models;

/// <summary>An immutable snapshot of the microphone (capture) processing settings.</summary>
public sealed class MicState
{
    public bool Enabled { get; init; }
    public AudioDevice? Device { get; init; }

    /// <summary>Recording gain, in dB (makeup boost applied after cleanup/EQ).</summary>
    public double Boost { get; init; }

    /// <summary>Voice-clarity EQ: rumble/pop high-pass, mud cut, presence lift, de-harsh.</summary>
    public bool VoiceClarity { get; init; }

    /// <summary>RNNoise background-noise removal via the bundled VST2 plugin.</summary>
    public bool NoiseSuppression { get; init; }

    /// <summary>Full path to the RNNoise plugin dll, if it has been installed.</summary>
    public string? PluginDllPath { get; init; }

    /// <summary>Voice changer on, with a chosen effect key (see VoiceEffectOption).</summary>
    public bool VoiceChangerOn { get; init; }
    public string VoiceEffect { get; init; } = "off";
}
