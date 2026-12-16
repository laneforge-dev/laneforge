using System.Buffers;
using Laneforge.Agents.Abstraction.Parts;
using Laneforge.Agents.Exceptions;
using Laneforge.Agents.Models.Hooks;
using Laneforge.Agents.Models.Identity;

namespace Laneforge.Testing.Agents;

public sealed class FakeAgentHooks(AgentId agent) : IAgentHooks
{
    private readonly Dictionary<AgentHookKind, AgentHookRequest> _requests = [];
    private readonly Dictionary<AgentHookKind, HookSpec> _specs = [];
    private readonly List<AgentHookResult> _formatted = [];

    public AgentHookInstallState InstallState { get; private set; } = new(AgentHookInstallStatus.Installed, null);
    public bool Trusted { get; private set; }
    public Exception? ChangeFailure { get; set; }
    public IReadOnlyList<AgentHookResult> Formatted => _formatted;

    public FakeAgentHooks OnParse(AgentHookKind kind, AgentHookRequest request)
    {
        lock (_requests)
        {
            _requests[kind] = request;
        }

        return this;
    }

    public FakeAgentHooks OnDescribe(AgentHookKind kind, HookSpec spec)
    {
        lock (_requests)
        {
            _specs[kind] = spec;
        }

        return this;
    }

    public FakeAgentHooks WithInstallState(AgentHookInstallState state)
    {
        InstallState = state;
        return this;
    }

    public HookSpec Describe(AgentHookKind kind)
    {
        lock (_requests)
        {
            return _specs.TryGetValue(kind, out var spec) ? spec : new HookSpec(true, TimeSpan.FromSeconds(4), kind == AgentHookKind.Wait, false);
        }
    }

    public AgentHookRequest Parse(AgentHookKind kind, ReadOnlyMemory<byte> payload)
    {
        lock (_requests)
        {
            return _requests.TryGetValue(kind, out var request) ? request : throw new AgentHookUnsupportedException(agent, kind);
        }
    }

    public void Format(AgentHookRequest request, AgentHookResult result, IBufferWriter<byte> output)
    {
        lock (_requests)
        {
            _formatted.Add(result);
        }

        if (result is not DefaultHookResult)
        {
            output.Write("{}"u8);
        }
    }

    public Task<AgentHookInstallState> InspectAsync(AgentSettings settings, CancellationToken cancellationToken) => Task.FromResult(InstallState);

    public Task InstallAsync(AgentSettings settings, CancellationToken cancellationToken)
    {
        if (ChangeFailure is { } failure)
        {
            return Task.FromException(failure);
        }

        InstallState = new AgentHookInstallState(AgentHookInstallStatus.Installed, null);
        return Task.CompletedTask;
    }

    public Task TrustAsync(AgentSettings settings, CancellationToken cancellationToken)
    {
        Trusted = true;
        return Task.CompletedTask;
    }

    public Task RemoveAsync(AgentSettings settings, CancellationToken cancellationToken)
    {
        InstallState = new AgentHookInstallState(AgentHookInstallStatus.NotInstalled, null);
        return Task.CompletedTask;
    }
}
