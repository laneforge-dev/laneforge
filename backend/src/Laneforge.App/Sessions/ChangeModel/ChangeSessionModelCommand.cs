using Laneforge.Contracts.Sessions.Models;
using Mediator;

namespace Laneforge.App.Sessions.ChangeModel;

public sealed record ChangeSessionModelCommand(Guid SessionId, string? Model, string? Effort) : ICommand<AgentSessionContract>;
