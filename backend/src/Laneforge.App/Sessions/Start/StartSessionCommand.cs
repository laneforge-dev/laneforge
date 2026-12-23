using Laneforge.Contracts.Sessions.Models;
using Mediator;

namespace Laneforge.App.Sessions.Start;

public sealed record StartSessionCommand(
    string? AgentId,
    Guid LaneId,
    string Prompt,
    string? Mode,
    IReadOnlyList<Guid> AttachmentIds,
    string? Model = null,
    string? Effort = null,
    AgentRunPurposeContract? Purpose = null) : ICommand<AgentSessionContract>;
