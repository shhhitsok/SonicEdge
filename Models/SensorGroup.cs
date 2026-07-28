using System.Collections.ObjectModel;

namespace SonicEdge.Models;

/// <summary>A hardware group (CPU / GPU / Motherboard) holding its sensor rows.</summary>
public sealed class SensorGroup
{
    public required string Key { get; init; }
    public required string Title { get; init; }
    public required string Glyph { get; init; }
    public ObservableCollection<SensorRow> Rows { get; } = new();
}
