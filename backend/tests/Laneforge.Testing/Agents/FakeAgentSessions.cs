using Laneforge.Agents.Abstraction.Parts;
using Laneforge.Agents.Models.Sessions;

namespace Laneforge.Testing.Agents;

public sealed class FakeAgentSessions : IAgentSessions
{
    private readonly Queue<FakeAgentSession> _next = new();
    private readonly List<FakeAgentSession> _created = [];
    private readonly List<AgentSessionOptions> _options = [];

    public IReadOnlyList<FakeAgentSession> Created => _created;
    public IReadOnlyList<AgentSessionOptions> Options => _options;

    public FakeAgentSessions NextSession(FakeAgentScript script) => NextSession(new FakeAgentSession(NewId(), script));

    public FakeAgentSessions NextSession(FakeAgentSession session)
    {
        lock (_next)
        {
            _next.Enqueue(session);
        }

        return this;
    }

    public Task<IAgentSession> StartAsync(AgentSessionOptions options, CancellationToken cancellationToken) => Create(null, options);

    public Task<IAgentSession> ResumeAsync(string externalSessionId, AgentSessionOptions options, CancellationToken cancellationToken) =>
        Create(externalSessionId, options);

    public Task<IAgentSession> ForkAsync(string externalSessionId, AgentSessionOptions options, CancellationToken cancellationToken) =>
        Create(null, options);

    internal Task<IAgentSession> Create(string? externalSessionId, AgentSessionOptions options)
    {
        lock (_next)
        {
            var session = _next.TryDequeue(out var queued) ? queued : new FakeAgentSession(externalSessionId ?? NewId());
            _created.Add(session);
            _options.Add(options);
            return Task.FromResult<IAgentSession>(session);
        }
    }

    private static string NewId() => Guid.NewGuid().ToString();
}
