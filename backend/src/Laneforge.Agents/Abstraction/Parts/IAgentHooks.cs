using System.Buffers;

namespace Laneforge.Agents.Abstraction.Parts;

public interface IAgentHooks
{
    HookSpec Describe(AgentHookKind kind);
    AgentHookRequest Parse(AgentHookKind kind, ReadOnlyMemory<byte> payload);
    void Format(AgentHookRequest request, AgentHookResult result, IBufferWriter<byte> output);
    Task<AgentHookInstallState> InspectAsync(AgentSettings settings, CancellationToken cancellationToken);
    Task InstallAsync(AgentSettings settings, CancellationToken cancellationToken);
    Task TrustAsync(AgentSettings settings, CancellationToken cancellationToken);
    Task RemoveAsync(AgentSettings settings, CancellationToken cancellationToken);
}
