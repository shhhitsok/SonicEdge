using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Threading;
using LibreHardwareMonitor.Hardware;
using SonicEdge.Models;
using SonicEdge.Services;

namespace SonicEdge.ViewModels;

/// <summary>Live CPU / GPU / motherboard temperatures and fan speeds (monitoring only).</summary>
public sealed class SensorsViewModel : INotifyPropertyChanged
{
    private readonly SensorService _svc = new();
    private readonly DispatcherTimer _timer;
    private readonly Dictionary<string, SensorRow> _rowsById = new();
    private bool _started;

    public ObservableCollection<SensorGroup> Groups { get; } = new();

    private string _statusText = "";
    public string StatusText
    {
        get => _statusText;
        private set { if (_statusText != value) { _statusText = value; OnPropertyChanged(); } }
    }

    public SensorsViewModel()
    {
        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.5) };
        _timer.Tick += (_, _) => Tick();
    }

    /// <summary>Opens the sensor driver and starts polling — called the first time the tab is shown.</summary>
    public void EnsureStarted()
    {
        if (_started) return;
        _started = true;

        StatusText = "Loading sensors…";
        _svc.Open();
        if (!_svc.Available)
        {
            StatusText = "Couldn't load the sensor driver"
                + (string.IsNullOrEmpty(_svc.Error) ? "." : $": {_svc.Error}");
            return;
        }

        Build();
        if (Groups.Count == 0)
        {
            StatusText = "No CPU, GPU or motherboard sensors were detected on this system.";
            return;
        }
        StatusText = "";
        _timer.Start();
    }

    private void Build()
    {
        var readings = _svc.Read()
            .Where(r => r.Kind is SensorType.Temperature or SensorType.Fan or SensorType.Control)
            .ToList();

        foreach (var key in new[] { "CPU", "GPU", "Motherboard" })
        {
            var groupReadings = readings.Where(r => r.Group == key).ToList();
            if (groupReadings.Count == 0) continue;

            var group = new SensorGroup { Key = key, Title = key, Glyph = GlyphFor(key) };
            foreach (var r in groupReadings)
            {
                var row = new SensorRow { Id = r.Id, Name = r.Name };
                _rowsById[r.Id] = row;
                Apply(row, r);
                group.Rows.Add(row);
            }
            Groups.Add(group);
        }
    }

    private void Tick()
    {
        foreach (var r in _svc.Read())
            if (_rowsById.TryGetValue(r.Id, out var row))
                Apply(row, r);
    }

    private static void Apply(SensorRow row, SensorReading r)
    {
        if (r.Value is not double v)
        {
            row.ValueText = "—";
            row.ValueBrush = SensorRow.Neutral;
            return;
        }

        switch (r.Kind)
        {
            case SensorType.Temperature:
                row.ValueText = $"{v:0.0} °C";
                row.ValueBrush = v < 55 ? SensorRow.Good : v < 75 ? SensorRow.Warn : SensorRow.Hot;
                break;
            case SensorType.Fan:
                row.ValueText = $"{v:0} RPM";
                row.ValueBrush = SensorRow.Neutral;
                break;
            case SensorType.Control:
                row.ValueText = $"{v:0} %";
                row.ValueBrush = SensorRow.Neutral;
                break;
            default:
                row.ValueText = $"{v:0}";
                row.ValueBrush = SensorRow.Neutral;
                break;
        }
    }

    private static string GlyphFor(string key) => key switch
    {
        "CPU" => "🧠",
        "GPU" => "🖥️",
        _ => "🔌",
    };

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? n = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));
}
