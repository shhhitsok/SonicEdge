using System.Diagnostics;

namespace SonicEdge.Gaming.Services;

/// <summary>Runs powercfg with a hidden window and captured output.</summary>
public static class PowerCfg
{
    public static (int ExitCode, string Output) Run(string arguments)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = "powercfg",
            Arguments = arguments,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };

        using var process = Process.Start(startInfo)
            ?? throw new InvalidOperationException("Failed to start powercfg.");
        var output = process.StandardOutput.ReadToEnd() + process.StandardError.ReadToEnd();
        process.WaitForExit();
        return (process.ExitCode, output);
    }
}
