using Laneforge.Contracts.Features.Settings.Endpoints.GetAgentTools;

namespace Laneforge.Host.Abstraction.Settings;

internal interface IAgentToolsCache
{
    Task<GetAgentToolsResponse> GetOrLoadAsync(
        Func<CancellationToken, Task<GetAgentToolsResponse>> load,
        CancellationToken cancellationToken);

    void Clear();
}
