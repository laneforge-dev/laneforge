using Laneforge.Contracts.Sessions.Models;
using Mediator;

namespace Laneforge.App.Sessions.Send;

public sealed record SendMessageCommand(Guid SessionId, string Prompt, IReadOnlyList<Guid> AttachmentIds) : ICommand<AgentSessionContract>;
