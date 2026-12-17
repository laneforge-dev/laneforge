using Laneforge.Contracts.Media.Models;
using Laneforge.Contracts.Media.Responses;
using Mediator;

namespace Laneforge.App.Media.List;

public sealed record GetAgentMediaQuery(
    Guid SessionId,
    AgentMediaKindContract? Kind,
    IReadOnlyList<string> Sources,
    string? Search,
    string? Before,
    Guid? Around,
    int? Limit) : IQuery<GetAgentMediaResponse>
{
    public const int DefaultLimit = 50;
}
