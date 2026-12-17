using Laneforge.Contracts.Sessions.Responses;
using Mediator;

namespace Laneforge.App.Sessions.Observed.Scan;

public sealed record ScanSessionsQuery : IQuery<ScanSessionsResponse>;
