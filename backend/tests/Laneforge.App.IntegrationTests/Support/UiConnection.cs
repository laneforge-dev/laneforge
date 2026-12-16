namespace Laneforge.App.IntegrationTests.Support;

internal sealed class UiConnection
{
    private volatile bool _connected;

    public bool Connected
    {
        get => _connected;
        set => _connected = value;
    }
}
