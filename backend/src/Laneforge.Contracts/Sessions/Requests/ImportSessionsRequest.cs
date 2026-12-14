using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.Contracts.Sessions.Requests;

public sealed record ImportSessionsRequest(IReadOnlyList<SessionImportKeyContract>? Sessions);
