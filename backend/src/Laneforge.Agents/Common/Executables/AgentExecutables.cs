using Laneforge.Agents.Common.Installation;
using Laneforge.Agents.Common.Instructions;
using Laneforge.Common.Abstraction.Environment;
using Laneforge.Common.Abstraction.Executables;
using Laneforge.Common.Executables;

namespace Laneforge.Agents.Common.Executables;

[SingletonService]
internal sealed class AgentExecutables(IExecutableLocator locator, IUserEnvironment environment, TimeProvider time)
{
    public Task<ExecutableLookup> FindAsync(ExecutableQuery query, CancellationToken cancellationToken) =>
        locator.FindAsync(query, cancellationToken);

    public async Task<string> ResolveAsync(AgentDescriptor agent, ExecutableQuery query, CancellationToken cancellationToken)
    {
        var lookup = await locator.FindAsync(query, cancellationToken);
        if (lookup.Found)
        {
            return lookup.Path!;
        }

        var readiness = new AgentReadinessBuilder(agent, time.GetUtcNow())
            .Fail(AgentReadinessStep.Executable, AgentReadinessMessages.NotFound(agent, lookup, query));
        throw new AgentUnavailableException(readiness);
    }

    public async Task<bool> HasRtkAsync(CancellationToken cancellationToken) =>
        (await locator.FindAsync(AgentInstructions.RtkQuery(environment.Home), cancellationToken)).Found;
}
