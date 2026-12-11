namespace Laneforge.Host.Features.Agents.Services;

[SingletonService]
internal sealed class SessionDiscovery
{
    private volatile bool _enabled;

    public bool Enabled
    {
        get => _enabled;
        set => _enabled = value;
    }
}
