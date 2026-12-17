using Laneforge.Contracts.Sessions.Models;
using Laneforge.Contracts.Sessions.Responses;
using Mediator;

namespace Laneforge.App.Sessions.Observed.Import;

public sealed record ImportSessionsCommand(IReadOnlyList<SessionImportKeyContract> Sessions) : ICommand<ImportSessionsResponse>;
