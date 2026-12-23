namespace Laneforge.App.Workspaces.Radar;

[SingletonService]
internal sealed class RadarReadSlots(IOptions<RadarOptions> options) : IDisposable
{
    private readonly SemaphoreSlim _slots = new(options.Value.ReadParallelism, options.Value.ReadParallelism);

    public async Task<T> RunAsync<T>(Func<CancellationToken, Task<T>> read, CancellationToken cancellationToken)
    {
        await _slots.WaitAsync(cancellationToken);
        try
        {
            return await read(cancellationToken);
        }
        finally
        {
            _slots.Release();
        }
    }

    public void Dispose() => _slots.Dispose();
}
