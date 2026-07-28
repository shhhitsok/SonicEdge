using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Media;

namespace SonicEdge.Models;

/// <summary>One live sensor reading (temperature, fan RPM, load…) in the Fans &amp; Sensors tab.</summary>
public sealed class SensorRow : INotifyPropertyChanged
{
    public required string Id { get; init; }
    public required string Name { get; init; }

    private string _valueText = "—";
    public string ValueText
    {
        get => _valueText;
        set { if (_valueText != value) { _valueText = value; OnPropertyChanged(); } }
    }

    private Brush _valueBrush = Neutral;
    public Brush ValueBrush
    {
        get => _valueBrush;
        set { if (!ReferenceEquals(_valueBrush, value)) { _valueBrush = value; OnPropertyChanged(); } }
    }

    public static readonly Brush Neutral = Freeze(0xF0, 0xF0, 0xF5);
    public static readonly Brush Good = Freeze(0x3F, 0xB9, 0x50);
    public static readonly Brush Warn = Freeze(0xE3, 0xB3, 0x41);
    public static readonly Brush Hot = Freeze(0xFF, 0x5C, 0x5C);

    private static Brush Freeze(byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
        brush.Freeze();
        return brush;
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? n = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));
}
