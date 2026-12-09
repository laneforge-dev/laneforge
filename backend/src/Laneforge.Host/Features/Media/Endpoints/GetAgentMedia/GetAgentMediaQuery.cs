using Laneforge.Contracts.Features.Media.Endpoints.GetAgentMedia;

namespace Laneforge.Host.Features.Media.Endpoints.GetAgentMedia;

internal sealed record GetAgentMediaQuery(
    Guid AgentId,
    string? Kind,
    IReadOnlyList<string> Sources,
    string? Search,
    string? Before,
    Guid? Around,
    int Limit) : IQuery<GetAgentMediaResponse>;
