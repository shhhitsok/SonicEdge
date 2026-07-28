using System.Management;

namespace SonicEdge.Gaming.Services;

/// <summary>
/// Creates a Windows System Restore point via WMI (SystemRestore class in
/// root\default). Failure is never fatal: System Restore may be disabled,
/// and Windows rate-limits restore point creation to one per 24 hours by
/// default — both are logged and the app carries on.
/// </summary>
public class RestorePointService
{
    private const int ModifySettings = 12;      // RestorePointType
    private const int BeginSystemChange = 100;  // EventType

    public bool TryCreateRestorePoint(string description, Action<string> log)
    {
        try
        {
            var scope = new ManagementScope(@"\\.\root\default");
            var path = new ManagementPath("SystemRestore");
            using var systemRestore = new ManagementClass(scope, path, new ObjectGetOptions());

            using var parameters = systemRestore.GetMethodParameters("CreateRestorePoint");
            parameters["Description"] = description;
            parameters["RestorePointType"] = ModifySettings;
            parameters["EventType"] = BeginSystemChange;

            using var result = systemRestore.InvokeMethod("CreateRestorePoint", parameters, null);
            var returnValue = Convert.ToUInt32(result["ReturnValue"]);

            switch (returnValue)
            {
                case 0:
                    log($"System Restore point \"{description}\" created.");
                    return true;
                case 1058:
                    log("System Restore is disabled on this machine — skipping restore point (backup.json still protects your settings).");
                    return false;
                default:
                    log($"Restore point not created (code {returnValue}). Windows only allows one restore point per 24 hours by default, so a recent one may already cover you.");
                    return false;
            }
        }
        catch (ManagementException ex)
        {
            log($"Restore point not created — {ex.Message} Windows may have rate-limited it (one per 24 hours) or System Restore may be disabled. Continuing; backup.json still protects your settings.");
            return false;
        }
        catch (Exception ex)
        {
            log($"Restore point not created — {ex.Message} Continuing; backup.json still protects your settings.");
            return false;
        }
    }
}
