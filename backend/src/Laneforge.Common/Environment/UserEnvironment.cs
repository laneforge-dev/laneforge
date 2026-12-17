using System.Collections;
using System.Runtime.Versioning;
using Laneforge.Common.Abstraction.Environment;
using Microsoft.Win32;

namespace Laneforge.Common.Environment;

[SingletonService(typeof(IUserEnvironment))]
internal sealed class UserEnvironment : IUserEnvironment
{
    private const string MachineEnvironmentKey = @"SYSTEM\CurrentControlSet\Control\Session Manager\Environment";

    public string Home =>
        OperatingSystem.IsWindows() && Variable("USERPROFILE") is { } profile && Path.IsPathFullyQualified(profile)
            ? profile
            : Folder(System.Environment.SpecialFolder.UserProfile);

    public string ApplicationData => Folder(System.Environment.SpecialFolder.ApplicationData);

    public string LocalApplicationData => Folder(System.Environment.SpecialFolder.LocalApplicationData);

    public string? Variable(string name) => System.Environment.GetEnvironmentVariable(name);

    public IReadOnlyDictionary<string, string?> Variables()
    {
        var comparer = OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
        var variables = new Dictionary<string, string?>(comparer);
        foreach (DictionaryEntry entry in System.Environment.GetEnvironmentVariables())
        {
            variables[(string)entry.Key] = entry.Value as string;
        }

        return variables;
    }

    public string FreshPath() =>
        OperatingSystem.IsWindows() ? ReadRegistryPath() : Variable("PATH") ?? string.Empty;

    [SupportedOSPlatform("windows")]
    private static string ReadRegistryPath()
    {
        using var userKey = Registry.CurrentUser.OpenSubKey("Environment");
        using var machineKey = Registry.LocalMachine.OpenSubKey(MachineEnvironmentKey);
        var user = userKey?.GetValue("Path") as string;
        var machine = machineKey?.GetValue("Path") as string;
        return System.Environment.ExpandEnvironmentVariables(
            string.Join(';', new[] { user, machine }.Where(value => !string.IsNullOrWhiteSpace(value))));
    }

    private static string Folder(System.Environment.SpecialFolder folder) => System.Environment.GetFolderPath(folder);
}
