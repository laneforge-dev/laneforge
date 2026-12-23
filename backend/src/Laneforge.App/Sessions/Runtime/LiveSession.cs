using Laneforge.Agents.Abstraction.Parts;
using Laneforge.Agents.Models.Events;
using Laneforge.Agents.Models.Identity;
using Laneforge.Common.Runtime;

namespace Laneforge.App.Sessions.Runtime;

internal sealed class LiveSession(LiveSessionStart start)
{
    private static readonly AsyncLocal<LiveSession?> CurrentLoop = new();

    private readonly Dictionary<string, Guid> _openInputs = new(StringComparer.Ordinal);
    private readonly Lock _gate = new();

    public Guid SessionId { get; } = start.SessionId;
    public Guid RepositoryId { get; } = start.RepositoryId;
    public Guid LaneId { get; } = start.LaneId;
    public AgentId AgentId { get; } = start.AgentId;
    public IAgentSession Session { get; } = start.Session;
    public KeyedLockLease LaneLease { get; } = start.LaneLease;
    public string Mode { get; set; } = start.Mode;
    public string? Model { get; private set; } = start.Model;
    public string? Effort { get; private set; } = start.Effort;
    public LiveStopReason? StopReason { get; private set; }
    public AgentStatus Status { get; set; } = AgentStatus.Starting;
    public Task Loop { get; set; } = Task.CompletedTask;

    public bool IsEnding => StopReason is LiveStopReason.Replace or LiveStopReason.Shutdown;

    public bool IsBusy => !IsEnding && Status is AgentStatus.Starting or AgentStatus.Running;

    public void EnterLoop() => CurrentLoop.Value = this;

    public void TrackInput(string requestId, Guid pendingInputId)
    {
        lock (_gate)
        {
            _openInputs[requestId] = pendingInputId;
        }
    }

    public Guid? TakeInput(string requestId)
    {
        lock (_gate)
        {
            return _openInputs.Remove(requestId, out var id) ? id : null;
        }
    }

    public void ClearInputs()
    {
        lock (_gate)
        {
            _openInputs.Clear();
        }
    }

    public async Task ApplyModelAsync(string? model, string? effort, CancellationToken cancellationToken)
    {
        if (Model == model && Effort == effort)
        {
            return;
        }

        await Session.ChangeModelAsync(model, effort, cancellationToken);
        Model = model;
        Effort = effort;
    }

    public async Task StopAsync(LiveStopReason reason, CancellationToken cancellationToken)
    {
        StopReason ??= reason;
        await Session.StopAsync(cancellationToken);
        if (!ReferenceEquals(CurrentLoop.Value, this))
        {
            await Loop.WaitAsync(cancellationToken);
        }
    }

    public async Task InterruptThenStopAsync(LiveStopReason reason, CancellationToken cancellationToken)
    {
        StopReason ??= reason;
        await Session.InterruptAsync(cancellationToken);
        await StopAsync(reason, cancellationToken);
    }
}
