using Laneforge.Contracts.Sessions.Models;
using Mediator;

namespace Laneforge.App.Sessions.Start;

public sealed record StartSessionCommand(
    string? AgentId,
    Guid LaneId,
    string Prompt,
    string? Mode,
    bool? ConciseResponses,
    bool? CompactCommandOutput,
    IReadOnlyList<Guid> AttachmentIds) : ICommand<AgentSessionContract>;
