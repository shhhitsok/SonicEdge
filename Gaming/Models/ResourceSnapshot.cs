namespace SonicEdge.Gaming.Models;

/// <summary>
/// A point-in-time reading of system resource usage. Persisted as the
/// "before" baseline the first time Apply is clicked, then compared against
/// live readings.
/// </summary>
public class ResourceSnapshot
{
    /// <summary>Null until two samples exist (CPU usage is a delta between samples).</summary>
    public double? CpuPercent { get; set; }

    public double RamUsedGb { get; set; }

    public double RamTotalGb { get; set; }

    public int ProcessCount { get; set; }

    public DateTime TakenAt { get; set; }

    public string CpuText => CpuPercent is null ? "—" : $"{CpuPercent:0}%";
    public string RamText => $"{RamUsedGb:0.0} GB";
    public string RamSubText => $"of {RamTotalGb:0} GB";
    public string ProcessText => ProcessCount == 0 ? "—" : ProcessCount.ToString();
}
