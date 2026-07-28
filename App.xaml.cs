using System.ComponentModel;
using System.Diagnostics;
using System.Security.Principal;
using System.Windows;
using SonicEdge.Views;

namespace SonicEdge;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Equalizer APO's config lives under Program Files, so we need admin rights
        // to write it. Relaunch elevated if we were started as a normal user.
        if (!IsRunningAsAdministrator())
        {
            RelaunchElevated();
            Shutdown();
            return;
        }

        var window = new MainWindow();
        MainWindow = window;
        window.Show();
    }

    private static bool IsRunningAsAdministrator()
    {
        using var identity = WindowsIdentity.GetCurrent();
        var principal = new WindowsPrincipal(identity);
        return principal.IsInRole(WindowsBuiltInRole.Administrator);
    }

    private static void RelaunchElevated()
    {
        var exePath = Environment.ProcessPath;
        if (exePath is null)
        {
            MessageBox.Show(
                "Could not determine the application path to relaunch elevated.\n" +
                "Please start SonicEdge as Administrator manually.",
                "SonicEdge", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = exePath,
                UseShellExecute = true,
                Verb = "runas",
                WorkingDirectory = Environment.CurrentDirectory,
            });
        }
        catch (Win32Exception)
        {
            // User declined the UAC prompt.
            MessageBox.Show(
                "SonicEdge needs administrator rights to write Equalizer APO's configuration.\n" +
                "The app will now close.",
                "SonicEdge", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}
