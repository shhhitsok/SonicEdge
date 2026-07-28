using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace SonicEdge.Models;

/// <summary>One band of the graphic equalizer (a peaking filter at a fixed frequency).</summary>
public sealed class EqBand : INotifyPropertyChanged
{
    public double Frequency { get; }
    public double Q { get; }

    public EqBand(double frequency, double q = 1.41)
    {
        Frequency = frequency;
        Q = q;
    }

    private double _gain;
    /// <summary>Gain in dB, clamped to the ±12 dB the UI exposes.</summary>
    public double Gain
    {
        get => _gain;
        set
        {
            var clamped = Math.Clamp(Math.Round(value, 1), -12, 12);
            if (Math.Abs(clamped - _gain) < 0.001) return;
            _gain = clamped;
            OnPropertyChanged();
            OnPropertyChanged(nameof(GainText));
        }
    }

    public string GainText => $"{(_gain > 0 ? "+" : "")}{_gain:0.#}";

    /// <summary>Compact label: "500", "1k", "16k".</summary>
    public string Label => Frequency >= 1000
        ? $"{Frequency / 1000:0.#}k"
        : $"{Frequency:0}";

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
