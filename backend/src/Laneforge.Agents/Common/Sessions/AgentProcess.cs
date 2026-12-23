using System.Threading.Channels;
using Laneforge.Agents.Abstraction.Processes;
using Laneforge.Agents.Common.Processes;

namespace Laneforge.Agents.Common.Sessions;

internal sealed class AgentProcess : IAsyncDisposable
{
    private const int LineCapacity = 256;

    private readonly IRunningProcess _process;
    private readonly Channel<IPooledBuffer<byte>> _lines = Channel.CreateBounded<IPooledBuffer<byte>>(
        new BoundedChannelOptions(LineCapacity) { SingleReader = true, SingleWriter = true, FullMode = BoundedChannelFullMode.Wait });
    private readonly SemaphoreSlim _writeLock = new(1, 1);
    private readonly CancellationTokenSource _pumpStop = new();
    private readonly Task _pump;
    private volatile bool _inputClosed;
    private int _disposed;

    private AgentProcess(IRunningProcess process)
    {
        _process = process;
        _pump = Task.Run(PumpAsync);
    }

    public int Id => _process.Id;

    public bool HasExited => _pump.IsCompleted;

    public string StandardErrorTail => TerminalText.Clean(_process.StandardErrorTail);

    public AgentExit Exit { get; private set; }

    public static AgentProcess Start(IAgentProcessStarter starter, AgentProcessStart start) => new(starter.Start(start));

    public IAsyncEnumerable<IPooledBuffer<byte>> ReadLinesAsync(CancellationToken cancellationToken) =>
        _lines.Reader.ReadAllAsync(cancellationToken);

    public async ValueTask WriteLineAsync(ReadOnlyMemory<byte> line, AgentId agentId, CancellationToken cancellationToken)
    {
        if (!await TryWriteLineAsync(line, cancellationToken))
        {
            throw new AgentSendFailedException(agentId, "The agent process is not running.", new AgentFailure(AgentFailureReason.ProcessNotRunning));
        }
    }

    public async ValueTask<bool> TryWriteLineAsync(ReadOnlyMemory<byte> line, CancellationToken cancellationToken)
    {
        if (HasExited || Volatile.Read(ref _disposed) != 0)
        {
            return false;
        }

        await _writeLock.WaitAsync(cancellationToken);
        try
        {
            if (_inputClosed || HasExited)
            {
                return false;
            }

            await _process.WriteLineAsync(line, cancellationToken);
            return true;
        }
        catch (IOException)
        {
            return false;
        }
        finally
        {
            _writeLock.Release();
        }
    }

    public async Task<AgentExit> WaitForExitAsync(CancellationToken cancellationToken)
    {
        await _pump.WaitAsync(cancellationToken);
        return Exit;
    }

    public async Task<AgentExit> StopAsync(TimeSpan timeout, CancellationToken cancellationToken)
    {
        if (HasExited || Volatile.Read(ref _disposed) != 0)
        {
            return Exit;
        }

        await CloseInputAsync();
        try
        {
            await _pump.WaitAsync(timeout, cancellationToken);
        }
        catch (TimeoutException)
        {
            await _process.StopAsync(TimeSpan.Zero, cancellationToken);
            await _pump.WaitAsync(cancellationToken);
        }

        return Exit;
    }

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) == 1)
        {
            return;
        }

        if (!_pump.IsCompleted)
        {
            await _pumpStop.CancelAsync();
            await _process.StopAsync(TimeSpan.Zero, CancellationToken.None);
            await _pump;
        }

        while (_lines.Reader.TryRead(out var line))
        {
            line.Dispose();
        }

        await _process.DisposeAsync();
        _pumpStop.Dispose();
        _writeLock.Dispose();
    }

    private async Task PumpAsync()
    {
        try
        {
            await foreach (var line in _process.ReadLinesAsync(_pumpStop.Token))
            {
                try
                {
                    await _lines.Writer.WriteAsync(line, _pumpStop.Token);
                }
                catch
                {
                    line.Dispose();
                    throw;
                }
            }

            Exit = AgentExit.Exited(await _process.WaitForExitAsync(_pumpStop.Token), StandardErrorTail);
        }
        catch (Exception exception) when (exception is IOException or InvalidOperationException or ProcessLineTooLongException)
        {
            Exit = AgentExit.Lost(exception.Message);
        }
        catch (OperationCanceledException) when (_pumpStop.IsCancellationRequested)
        {
            Exit = AgentExit.Lost("The agent process was stopped.");
        }
        finally
        {
            _inputClosed = true;
            _lines.Writer.TryComplete();
        }
    }

    private async Task CloseInputAsync()
    {
        await _writeLock.WaitAsync();
        try
        {
            if (!_inputClosed)
            {
                _inputClosed = true;
                _process.CloseInput();
            }
        }
        catch (IOException)
        {
        }
        finally
        {
            _writeLock.Release();
        }
    }
}
