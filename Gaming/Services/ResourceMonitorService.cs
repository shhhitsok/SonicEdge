using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using SonicEdge.Gaming.Models;

namespace SonicEdge.Gaming.Services;

/// <summary>
/// Samples system-wide CPU load (via GetSystemTimes deltas), physical RAM
/// usage (GlobalMemoryStatusEx) and the process count. Also persists the
/// "before" baseline snapshot next to backup.json so the before/after
/// comparison survives app restarts.
/// </summary>
public class ResourceMonitorService
{
    private static readonly JsonSerializerOptions SerializerOptions = new() { WriteIndented = true };

    private ulong _previousIdle;
    private ulong _previousTotal;
    private bool _hasPreviousSample;

    private string BaselineFilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        "GameModeSwitcher", "resource-baseline.json");

    public ResourceSnapshot Sample()
    {
        var snapshot = new ResourceSnapshot { TakenAt = DateTime.Now };

        try
        {
            if (GetSystemTimes(out var idleTime, out var kernelTime, out var userTime))
            {
                var idle = ToUInt64(idleTime);
                // Kernel time includes idle time, so kernel + user is the total.
                var total = ToUInt64(kernelTime) + ToUInt64(userTime);

                if (_hasPreviousSample && total > _previousTotal)
                {
                    var idleDelta = idle - _previousIdle;
                    var totalDelta = total - _previousTotal;
                    snapshot.CpuPercent = Math.Clamp((1.0 - (double)idleDelta / totalDelta) * 100.0, 0, 100);
                }
                _previousIdle = idle;
                _previousTotal = total;
                _hasPreviousSample = true;
            }
        }
        catch
        {
            // CPU reading stays null.
        }

        try
        {
            var memoryStatus = new MEMORYSTATUSEX { dwLength = (uint)Marshal.SizeOf<MEMORYSTATUSEX>() };
            if (GlobalMemoryStatusEx(ref memoryStatus))
            {
                const double bytesPerGb = 1024.0 * 1024.0 * 1024.0;
                snapshot.RamTotalGb = memoryStatus.ullTotalPhys / bytesPerGb;
                snapshot.RamUsedGb = (memoryStatus.ullTotalPhys - memoryStatus.ullAvailPhys) / bytesPerGb;
            }
        }
        catch
        {
            // RAM readings stay 0.
        }

        try
        {
            var processes = Process.GetProcesses();
            snapshot.ProcessCount = processes.Length;
            foreach (var process in processes)
            {
                process.Dispose();
            }
        }
        catch
        {
            // Process count stays 0.
        }

        return snapshot;
    }

    public ResourceSnapshot? LoadBaseline()
    {
        try
        {
            if (!File.Exists(BaselineFilePath))
            {
                return null;
            }
            return JsonSerializer.Deserialize<ResourceSnapshot>(File.ReadAllText(BaselineFilePath));
        }
        catch
        {
            return null;
        }
    }

    public void SaveBaseline(ResourceSnapshot snapshot, Action<string> log)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(BaselineFilePath)!);
            File.WriteAllText(BaselineFilePath, JsonSerializer.Serialize(snapshot, SerializerOptions));
        }
        catch (Exception ex)
        {
            log($"Resource baseline could not be saved — {ex.Message}");
        }
    }

    private static ulong ToUInt64(System.Runtime.InteropServices.ComTypes.FILETIME fileTime) =>
        ((ulong)(uint)fileTime.dwHighDateTime << 32) | (uint)fileTime.dwLowDateTime;

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetSystemTimes(
        out System.Runtime.InteropServices.ComTypes.FILETIME lpIdleTime,
        out System.Runtime.InteropServices.ComTypes.FILETIME lpKernelTime,
        out System.Runtime.InteropServices.ComTypes.FILETIME lpUserTime);

    [StructLayout(LayoutKind.Sequential)]
    private struct MEMORYSTATUSEX
    {
        public uint dwLength;
        public uint dwMemoryLoad;
        public ulong ullTotalPhys;
        public ulong ullAvailPhys;
        public ulong ullTotalPageFile;
        public ulong ullAvailPageFile;
        public ulong ullTotalVirtual;
        public ulong ullAvailVirtual;
        public ulong ullAvailExtendedVirtual;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);
}
