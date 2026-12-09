using Laneforge.Host.Features.Media.Models;

namespace Laneforge.Host.Features.Media.Endpoints.GetAgentMediaContent;

internal sealed record GetAgentMediaContentQuery(Guid AgentId, Guid MediaId) : IQuery<MediaContent>;
