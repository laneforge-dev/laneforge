using Laneforge.Common.Abstraction.Memory;

namespace Laneforge.Common.Abstraction.Processes;

public interface IRunningProcess : IAsyncDisposable
{
    int Id { get; }
    bool HasExited { get; }
    int? ExitCode { get; }
    string StandardErrorTail { get; }
    IAsyncEnumerable<IPooledBuffer<byte>> ReadLinesAsync(CancellationToken cancellationToken);
    ValueTask WriteLineAsync(ReadOnlyMemory<byte> line, CancellationToken cancellationToken);
    ValueTask<bool> TryWriteLineAsync(ReadOnlyMemory<byte> line, CancellationToken cancellationToken);
    void CloseInput();
    Task<int> WaitForExitAsync(CancellationToken cancellationToken);
    Task<int> StopAsync(TimeSpan grace, CancellationToken cancellationToken);
}
