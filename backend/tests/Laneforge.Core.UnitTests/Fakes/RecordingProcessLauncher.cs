using System.Diagnostics;
using Laneforge.Core.Abstraction.Agents;

namespace Laneforge.Core.UnitTests.Fakes;

internal sealed class RecordingProcessLauncher(IAgentProcessLauncher inner, IReadOnlyDictionary<string, string>? environment = null)
    : IAgentProcessLauncher
{
    public List<ProcessStartInfo> Started { get; } = [];

    public ProcessStartInfo CreateStartInfo(string executablePath, string? workingDirectory, IReadOnlyList<string> arguments) =>
        inner.CreateStartInfo(executablePath, workingDirectory, arguments);

    public Process? Start(ProcessStartInfo startInfo)
    {
        foreach (var (name, value) in environment ?? new Dictionary<string, string>())
        {
            startInfo.Environment[name] = value;
        }

        Started.Add(startInfo);
        return inner.Start(startInfo);
    }
}
