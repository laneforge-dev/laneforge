using System.Runtime.Versioning;
using Microsoft.Win32;

namespace Laneforge.Common.Executables.Windows;

[SupportedOSPlatform("windows")]
internal static class WindowsEnvironmentPath
{
    public static string Read()
    {
        var user = Registry.CurrentUser.OpenSubKey("Environment")?.GetValue("Path") as string;
        var machine = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Session Manager\Environment")?.GetValue("Path") as string;
        return Environment.ExpandEnvironmentVariables(string.Join(';', new[] { user, machine }.Where(value => !string.IsNullOrWhiteSpace(value))));
    }
}
