using LibreHardwareMonitor.Hardware;

namespace SonicEdge.Services;

public sealed class SensorReading
{
    public required string Id { get; init; }
    public required string Group { get; init; }   // CPU / GPU / Motherboard
    public required string Hardware { get; init; }
    public required string Name { get; init; }
    public required SensorType Kind { get; init; }
    public double? Value { get; init; }
}

/// <summary>
/// Reads CPU / GPU / motherboard temperatures and fan speeds via LibreHardwareMonitor.
/// Monitoring only — no fan control. Loads a kernel driver on Open() (needs admin).
/// </summary>
public sealed class SensorService : IDisposable
{
    private Computer? _computer;

    public bool Available { get; private set; }
    public string? Error { get; private set; }

    public void Open()
    {
        try
        {
            _computer = new Computer
            {
                IsCpuEnabled = true,
                IsGpuEnabled = true,
                IsMotherboardEnabled = true,
                IsControllerEnabled = true,
            };
            _computer.Open();
            Available = true;
        }
        catch (Exception ex)
        {
            Error = ex.Message;
            Available = false;
        }
    }

    public List<SensorReading> Read()
    {
        var list = new List<SensorReading>();
        if (_computer is null) return list;

        try
        {
            foreach (var hw in _computer.Hardware)
                Traverse(hw, GroupFor(hw.HardwareType), list);
        }
        catch
        {
            // A flaky sensor read shouldn't take down the UI.
        }
        return list;
    }

    private static void Traverse(IHardware hw, string group, List<SensorReading> list)
    {
        hw.Update();
        foreach (var s in hw.Sensors)
        {
            if (s.SensorType is SensorType.Temperature or SensorType.Fan or SensorType.Load or SensorType.Control)
            {
                list.Add(new SensorReading
                {
                    Id = s.Identifier.ToString(),
                    Group = group,
                    Hardware = hw.Name,
                    Name = s.Name,
                    Kind = s.SensorType,
                    Value = s.Value,
                });
            }
        }
        foreach (var sub in hw.SubHardware)
            Traverse(sub, group, list);
    }

    private static string GroupFor(HardwareType t) => t switch
    {
        HardwareType.Cpu => "CPU",
        HardwareType.GpuNvidia or HardwareType.GpuAmd or HardwareType.GpuIntel => "GPU",
        HardwareType.Motherboard or HardwareType.SuperIO => "Motherboard",
        _ => "Other",
    };

    public void Dispose()
    {
        try { _computer?.Close(); } catch { /* ignore */ }
        _computer = null;
    }
}
