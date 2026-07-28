using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace SonicEdge.Models;

/// <summary>A selectable fun voice effect for the Voice FX grid.</summary>
public sealed class VoiceEffectOption : INotifyPropertyChanged
{
    public required string Key { get; init; }
    public required string Emoji { get; init; }
    public required string Name { get; init; }
    public required string Blurb { get; init; }

    private bool _isSelected;
    public bool IsSelected
    {
        get => _isSelected;
        set { if (_isSelected != value) { _isSelected = value; OnPropertyChanged(); } }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? n = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));

    public static IReadOnlyList<VoiceEffectOption> All => new[]
    {
        new VoiceEffectOption { Key = "off",        Emoji = "🎤", Name = "Normal",     Blurb = "Your real voice" },
        new VoiceEffectOption { Key = "telephone",  Emoji = "📞", Name = "Telephone",  Blurb = "Tinny phone line" },
        new VoiceEffectOption { Key = "megaphone",  Emoji = "📢", Name = "Megaphone",  Blurb = "Loud & bullhorn" },
        new VoiceEffectOption { Key = "radio",      Emoji = "📻", Name = "Radio",      Blurb = "Old-time broadcast" },
        new VoiceEffectOption { Key = "underwater", Emoji = "🌊", Name = "Underwater", Blurb = "Muffled & deep" },
        new VoiceEffectOption { Key = "villain",    Emoji = "😈", Name = "Villain",    Blurb = "Dark & boomy" },
        new VoiceEffectOption { Key = "squeaky",    Emoji = "🐿️", Name = "Squeaky",    Blurb = "Thin & bright" },
    };
}
