using Laneforge.Agents.Abstraction.Parts;
using Laneforge.Agents.Models.Sessions;

namespace Laneforge.Testing.Agents;

public sealed class FakeAgentSessions : IAgentSessions
{
    private readonly Queue<FakeAgentSession> _next = new();
    private readonly List<FakeAgentSession> _created = [];
    private readonly List<AgentSessionOptions> _options = [];
    private readonly List<string?> _resumed = [];
    private Exception? _failure;

    public IReadOnlyList<FakeAgentSession> Created => _created;
    public IReadOnlyList<AgentSessionOptions> Options => _options;
    public IReadOnlyList<string?> Resumed => _resumed;

    public FakeAgentSessions FailNext(Exception exception)
    {
        _failure = exception;
        return this;
    }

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
        if (Interlocked.Exchange(ref _failure, null) is { } failure)
        {
            return Task.FromException<IAgentSession>(failure);
        }

        lock (_next)
        {
            var session = _next.TryDequeue(out var queued) ? queued : new FakeAgentSession(externalSessionId ?? NewId());
            _created.Add(session);
            _options.Add(options);
            _resumed.Add(externalSessionId);
            return Task.FromResult<IAgentSession>(session);
        }
    }

    private static string NewId() => Guid.NewGuid().ToString();
}
