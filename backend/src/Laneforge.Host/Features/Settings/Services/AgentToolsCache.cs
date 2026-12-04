using Laneforge.Contracts.Features.Settings.Endpoints.GetAgentTools;
using Laneforge.Host.Abstraction.Settings;

namespace Laneforge.Host.Features.Settings.Services;

[SingletonService(typeof(IAgentToolsCache))]
internal sealed class AgentToolsCache(TimeProvider timeProvider) : IAgentToolsCache
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromSeconds(30);

    private readonly Lock _lock = new();
    private GetAgentToolsResponse? _value;
    private long _loadedAt;
    private int _generation;

    public async Task<GetAgentToolsResponse> GetOrLoadAsync(
        Func<CancellationToken, Task<GetAgentToolsResponse>> load,
        CancellationToken cancellationToken)
    {
        int generation;
        lock (_lock)
        {
            if (_value is { } cached && timeProvider.GetElapsedTime(_loadedAt) < Lifetime)
            {
                return cached;
            }

            generation = _generation;
        }

        var loaded = await load(cancellationToken);
        lock (_lock)
        {
            if (generation == _generation)
            {
                _value = loaded;
                _loadedAt = timeProvider.GetTimestamp();
            }
        }

        return loaded;
    }

    public void Clear()
    {
        lock (_lock)
        {
            _value = null;
            _generation++;
        }
    }
}
