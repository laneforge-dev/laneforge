using Laneforge.Contracts.Features.SessionImports.Endpoints.ImportSessions;
using Laneforge.Contracts.Features.SessionImports.Models;

namespace Laneforge.Host.Features.SessionImports.Endpoints.ImportSessions;

internal sealed record ImportSessionsCommand(IReadOnlyList<SessionImportKeyContract> Sessions) : ICommand<ImportSessionsResponse>;
