using System.Diagnostics;

namespace SonicEdge.Gaming.Services;

/// <summary>Runs schtasks.exe with a hidden window and captured output.</summary>
public static class SchTasks
{
    public static (int ExitCode, string Output) Run(string arguments)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = "schtasks",
            Arguments = arguments,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };

        using var process = Process.Start(startInfo)
            ?? throw new InvalidOperationException("Failed to start schtasks.");
        var output = process.StandardOutput.ReadToEnd() + process.StandardError.ReadToEnd();
        process.WaitForExit();
        return (process.ExitCode, output);
    }
}
