using System.ComponentModel;
using System.Runtime.CompilerServices;
using SonicEdge.Gaming.Services;

namespace SonicEdge.Gaming.Models;

/// <summary>
/// UI state for one tweak: the checkbox, the live Applied/Normal status,
/// and the underlying <see cref="ITweak"/> that does the work.
/// </summary>
public class TweakState : INotifyPropertyChanged
{
    public TweakState(ITweak tweak, bool isChecked)
    {
        Tweak = tweak;
        _isChecked = isChecked;
    }

    public ITweak Tweak { get; }

    public string Name => Tweak.Name;
    public string Description => Tweak.Description;
    public string Category => Tweak.Category;
    public bool IsRisky => Tweak.IsRisky;

    private bool _isChecked;
    public bool IsChecked
    {
        get => _isChecked;
        set => SetField(ref _isChecked, value);
    }

    private bool _isApplied;
    public bool IsApplied
    {
        get => _isApplied;
        set
        {
            if (SetField(ref _isApplied, value))
            {
                OnPropertyChanged(nameof(StatusText));
            }
        }
    }

    public string StatusText => IsApplied ? "Applied" : "Normal";

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

    private bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }
        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }
}
