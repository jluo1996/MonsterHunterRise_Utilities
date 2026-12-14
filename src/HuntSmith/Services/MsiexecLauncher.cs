using System.ComponentModel;
using System.Diagnostics;

namespace HuntSmith.Services;

public sealed class MsiexecLauncher : IUpdateInstallerLauncher
{
    private const int ErrorCancelled = 1223;

    public bool Launch(string msiPath)
    {
        try
        {
            _ = Process.Start(new ProcessStartInfo("msiexec.exe", $"/i \"{msiPath}\" /passive")
            {
                UseShellExecute = true,
                Verb = "runas"
            });
            return true;
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == ErrorCancelled)
        {
            return false;
        }
    }
}
