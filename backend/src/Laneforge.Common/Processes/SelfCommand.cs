using System.Diagnostics;

namespace Laneforge.Common.Processes;

[SingletonService]
internal sealed class SelfCommand
{
    public ProcessStartInfo? Create(string? executable, IReadOnlyList<string> arguments)
    {
        executable ??= System.Environment.ProcessPath;
        if (executable is null)
        {
            return null;
        }

        var startInfo = new ProcessStartInfo(executable)
        {
            UseShellExecute = false,
            CreateNoWindow = true
        };
        if (string.Equals(Path.GetFileNameWithoutExtension(executable), "dotnet", StringComparison.OrdinalIgnoreCase))
        {
            startInfo.ArgumentList.Add(System.Environment.GetCommandLineArgs()[0]);
        }

        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        return startInfo;
    }
}
