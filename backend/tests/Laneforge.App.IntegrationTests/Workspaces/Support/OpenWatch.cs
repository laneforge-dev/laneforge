namespace Laneforge.App.IntegrationTests.Workspaces.Support;

internal sealed class OpenWatch(BlockingWatchFactory factory) : IDisposable
{
    public void Dispose() => factory.Close();
}
