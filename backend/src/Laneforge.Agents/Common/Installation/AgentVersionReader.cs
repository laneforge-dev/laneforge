using System.Collections.Frozen;
using Laneforge.Agents.Common.Processes;

namespace Laneforge.Agents.Common.Installation;

[SingletonService]
internal sealed class AgentVersionReader(AgentCli cli)
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    public async Task<AgentVersion?> ReadAsync(string executable, IReadOnlyDictionary<string, string?>? environment, CancellationToken cancellationToken)
    {
        var result = await cli.RunAsync(
            new AgentProcessStart(executable, ["--version"], null, environment ?? FrozenDictionary<string, string?>.Empty),
            Timeout,
            cancellationToken);
        return result.Succeeded && AgentVersion.TryParse(result.Output, out var version) ? version : null;
    }
}
