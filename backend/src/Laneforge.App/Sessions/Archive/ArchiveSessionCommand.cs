using Laneforge.Contracts.Sessions.Models;
using Mediator;

namespace Laneforge.App.Sessions.Archive;

public sealed record ArchiveSessionCommand(Guid SessionId) : ICommand<AgentSessionContract>;
