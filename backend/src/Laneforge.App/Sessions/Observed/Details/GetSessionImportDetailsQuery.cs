using Laneforge.Contracts.Sessions.Responses;
using Mediator;

namespace Laneforge.App.Sessions.Observed.Details;

public sealed record GetSessionImportDetailsQuery(string AgentId, string ExternalSessionId) : IQuery<GetSessionImportDetailsResponse>;
