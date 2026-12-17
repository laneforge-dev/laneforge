using Laneforge.Contracts.Sessions.Models;
using Mediator;

namespace Laneforge.App.Live.CancelQueuedMessage;

public sealed record CancelQueuedMessageCommand(Guid SessionId, Guid MessageId) : ICommand<AgentSessionContract>;
