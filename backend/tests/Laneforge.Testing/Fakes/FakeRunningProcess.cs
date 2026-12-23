using System.Runtime.CompilerServices;
using System.Text;
using Laneforge.Common.Abstraction.Memory;
using Laneforge.Common.Abstraction.Processes;

namespace Laneforge.Testing.Fakes;

public sealed class FakeRunningProcess(FakeProcessScript script, IBufferPool pool) : IRunningProcess
{
    private static int _nextId = 10_000;
    private readonly List<byte[]> _input = [];
    private bool _inputClosed;
    private bool _exited;

    public int Id { get; } = Interlocked.Increment(ref _nextId);
    public bool HasExited => _exited;
    public int? ExitCode => _exited ? script.ExitCode : null;
    public string StandardErrorTail => script.StandardError;
    public IReadOnlyList<byte[]> Input => _input;
    public bool InputClosed => _inputClosed;

    public async IAsyncEnumerable<IPooledBuffer<byte>> ReadLinesAsync(
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        if (script.Delay > TimeSpan.Zero)
        {
            await Task.Delay(script.Delay, cancellationToken);
        }

        foreach (var line in script.OutputLines)
        {
            cancellationToken.ThrowIfCancellationRequested();
            yield return pool.Copy(Encoding.UTF8.GetBytes(line));
        }
    }

    public ValueTask WriteLineAsync(ReadOnlyMemory<byte> line, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (_inputClosed)
        {
            throw new IOException("Process input is closed.");
        }

        _input.Add(line.ToArray());
        return ValueTask.CompletedTask;
    }

    public async ValueTask<bool> TryWriteLineAsync(ReadOnlyMemory<byte> line, CancellationToken cancellationToken)
    {
        if (_inputClosed)
        {
            return false;
        }

        await WriteLineAsync(line, cancellationToken);
        return true;
    }

    public void CloseInput() => _inputClosed = true;

    public async Task<int> WaitForExitAsync(CancellationToken cancellationToken)
    {
        if (script.Delay > TimeSpan.Zero)
        {
            await Task.Delay(script.Delay, cancellationToken);
        }

        _exited = true;
        return script.ExitCode;
    }

    public Task<int> StopAsync(TimeSpan grace, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _exited = true;
        return Task.FromResult(script.ExitCode);
    }

    public ValueTask DisposeAsync()
    {
        _exited = true;
        return ValueTask.CompletedTask;
    }
}
