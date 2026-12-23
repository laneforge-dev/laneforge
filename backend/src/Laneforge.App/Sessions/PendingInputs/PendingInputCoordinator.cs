using Laneforge.Agents.Models.PendingInputs;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Mappers;
using Laneforge.App.Sessions.Models;
using Laneforge.Contracts.Events;
using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.App.Sessions.PendingInputs;

[ScopedService]
internal sealed class PendingInputCoordinator(PendingInputs inputs, TimeProvider time)
{
    public PendingInputEntry Open(IUnitOfWork work, AgentSessionRecord session, PendingInputSourceContract source, PendingInputRequest request, string inputFingerprint) =>
        Open(work, Guid.NewGuid(), session, source, request, inputFingerprint);

    public PendingInputEntry Open(IUnitOfWork work, Guid id, AgentSessionRecord session, PendingInputSourceContract source, PendingInputRequest request, string inputFingerprint)
    {
        var entry = new PendingInputEntry(id, session.Id, session.LaneId, source, request, inputFingerprint, time.GetUtcNow());
        inputs.Open(entry);
        work.Events.Publish(new PendingInputChanged(entry.LaneId, Mapper.Map(entry)));
        work.Events.Add(new LanePendingInputsChanged(entry.LaneId));
        return entry;
    }

    public bool Resolve(IUnitOfWork work, Guid id, PendingInputStatusContract status, PendingInputAnswer? answer)
    {
        if (inputs.Take(id) is not { } entry)
        {
            return false;
        }

        var record = Mapper.MapResolved(entry, status, answer, time.GetUtcNow());
        work.Store.ResolvedPendingInputs.Add(record);
        work.Events.Publish(new PendingInputChanged(entry.LaneId, Mapper.Map(record)));
        work.Events.Add(new PendingInputResolved(id, answer));
        work.Events.Add(new LanePendingInputsChanged(entry.LaneId));
        return true;
    }

    public void ResolveAll(IUnitOfWork work, Guid sessionId, PendingInputSourceContract? source, PendingInputStatusContract status)
    {
        foreach (var entry in inputs.OpenFor(sessionId, source))
        {
            Resolve(work, entry.Id, status, null);
        }
    }

    public void ResolveMatching(IUnitOfWork work, Guid sessionId, string? toolUseId, string inputFingerprint, PendingInputStatusContract status)
    {
        foreach (var entry in inputs.OpenFor(sessionId, PendingInputSourceContract.Hook))
        {
            var sameTool = toolUseId is not null && string.Equals(entry.Request.ToolUseId, toolUseId, StringComparison.Ordinal);
            if (sameTool || string.Equals(entry.InputFingerprint, inputFingerprint, StringComparison.Ordinal))
            {
                Resolve(work, entry.Id, status, null);
            }
        }
    }

    public IReadOnlyList<PendingInputEntry> CoveredBySessionGrant(PendingInputEntry granted)
    {
        var covered = new List<PendingInputEntry>();
        foreach (var entry in inputs.OpenFor(granted.SessionId, granted.Source))
        {
            if (entry.Id != granted.Id && entry.Request.IsCoveredBySessionGrantOf(granted.Request))
            {
                covered.Add(entry);
            }
        }

        return covered;
    }

    public IReadOnlyList<PendingInputEntry> OpenFor(Guid sessionId, PendingInputSourceContract? source) => inputs.OpenFor(sessionId, source);

    public PendingInputEntry? Find(Guid id) => inputs.Find(id);
}
