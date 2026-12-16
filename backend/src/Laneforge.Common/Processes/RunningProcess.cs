using System.IO.Pipelines;
using System.Runtime.CompilerServices;
using Laneforge.Common.Abstraction.Memory;
using Laneforge.Common.Abstraction.Processes;

namespace Laneforge.Common.Processes;

internal sealed class RunningProcess : IRunningProcess
{
    private readonly System.Diagnostics.Process _process;
    private readonly ProcessRequest _request;
    private readonly IBufferPool _pool;
    private readonly IProcessControl _control;
    private readonly PipeReader? _output;
    private readonly ProcessErrorTail _errors;
    private readonly Task _errorPump;
    private readonly SemaphoreSlim _writeGate = new(1, 1);
    private readonly int _maxLineBytes;
    private int _reading;
    private int _disposed;

    public RunningProcess(
        System.Diagnostics.Process process,
        ProcessRequest request,
        ProcessOptions options,
        IBufferPool pool,
        IProcessControl control)
    {
        _process = process;
        _request = request;
        _pool = pool;
        _control = control;
        _maxLineBytes = request.MaxLineBytes ?? options.MaxLineBytes;
        _errors = new ProcessErrorTail(options.StandardErrorTailBytes);
        if (request.Launch is ProcessLaunch.Attached)
        {
            _output = PipeReader.Create(process.StandardOutput.BaseStream);
            _errorPump = PumpErrorsAsync(process.StandardError.BaseStream);
            if (!request.Input.IsEmpty)
            {
                _ = WriteInputAndCloseAsync(request.Input);
            }
        }
        else
        {
            _errorPump = Task.CompletedTask;
        }
    }

    public int Id => _process.Id;
    public bool HasExited => _process.HasExited;
    public int? ExitCode => _process.HasExited ? _process.ExitCode : null;
    public string StandardErrorTail => _errors.ToString();

    public async IAsyncEnumerable<IPooledBuffer<byte>> ReadLinesAsync([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        if (_output is null)
        {
            yield break;
        }

        if (Interlocked.Exchange(ref _reading, 1) != 0)
        {
            throw new InvalidOperationException("Process output can only be read once.");
        }

        while (true)
        {
            var read = await _output.ReadAsync(cancellationToken);
            var buffer = read.Buffer;
            try
            {
                while (ProcessLineReader.TryReadLine(ref buffer, _maxLineBytes, out var line, _request.Executable))
                {
                    yield return _pool.Copy(line);
                }

                if (read.IsCompleted)
                {
                    if (!buffer.IsEmpty)
                    {
                        if (buffer.Length > _maxLineBytes)
                        {
                            throw new ProcessLineTooLongException(_request.Executable, _maxLineBytes);
                        }

                        yield return _pool.Copy(buffer);
                        buffer = buffer.Slice(buffer.End);
                    }

                    yield break;
                }
            }
            finally
            {
                _output.AdvanceTo(buffer.Start, buffer.End);
            }
        }
    }

    public async Task<bool> ReadAllAsync(IPooledBuffer<byte> output, long? maxBytes, CancellationToken cancellationToken)
    {
        if (_output is null)
        {
            return false;
        }

        if (Interlocked.Exchange(ref _reading, 1) != 0)
        {
            throw new InvalidOperationException("Process output can only be read once.");
        }

        while (true)
        {
            var read = await _output.ReadAsync(cancellationToken);
            var buffer = read.Buffer;
            var room = maxBytes is { } limit ? limit - output.Length : long.MaxValue;
            var truncated = buffer.Length > room;
            if (truncated)
            {
                buffer = buffer.Slice(0, room);
            }

            foreach (var segment in buffer)
            {
                output.Append(segment.Span);
            }

            _output.AdvanceTo(buffer.End);
            if (truncated)
            {
                return true;
            }

            if (read.IsCompleted)
            {
                return false;
            }
        }
    }

    public async ValueTask WriteLineAsync(ReadOnlyMemory<byte> line, CancellationToken cancellationToken)
    {
        if (!await TryWriteLineAsync(line, cancellationToken))
        {
            throw new IOException("Process input is closed.");
        }
    }

    public async ValueTask<bool> TryWriteLineAsync(ReadOnlyMemory<byte> line, CancellationToken cancellationToken)
    {
        if (_request.Launch is not ProcessLaunch.Attached || _process.HasExited)
        {
            return false;
        }

        await _writeGate.WaitAsync(cancellationToken);
        try
        {
            await _process.StandardInput.BaseStream.WriteAsync(line, cancellationToken);
            await _process.StandardInput.BaseStream.WriteAsync("\n"u8.ToArray(), cancellationToken);
            await _process.StandardInput.BaseStream.FlushAsync(cancellationToken);
            return true;
        }
        catch (Exception exception) when (exception is IOException or ObjectDisposedException or InvalidOperationException)
        {
            return false;
        }
        finally
        {
            _writeGate.Release();
        }
    }

    public void CloseInput()
    {
        if (_request.Launch is ProcessLaunch.Attached)
        {
            _process.StandardInput.Close();
        }
    }

    public async Task<int> WaitForExitAsync(CancellationToken cancellationToken)
    {
        await _process.WaitForExitAsync(cancellationToken);
        await _errorPump;
        return _process.ExitCode;
    }

    public Task<int> StopAsync(TimeSpan grace, CancellationToken cancellationToken) => StopCoreAsync(grace, cancellationToken);

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        if (_request.Launch is not ProcessLaunch.Detached && !_process.HasExited)
        {
            try
            {
                _process.Kill(entireProcessTree: true);
                await _process.WaitForExitAsync();
            }
            catch (InvalidOperationException)
            {
            }
        }

        if (_output is not null)
        {
            await _output.CompleteAsync();
        }

        _writeGate.Dispose();
        _process.Dispose();
    }

    private async Task<int> StopCoreAsync(TimeSpan grace, CancellationToken cancellationToken)
    {
        await _control.StopAsync(Id, grace, cancellationToken);
        return await WaitForExitAsync(cancellationToken);
    }

    private async Task WriteInputAndCloseAsync(ReadOnlyMemory<byte> input)
    {
        try
        {
            await _process.StandardInput.BaseStream.WriteAsync(input);
            await _process.StandardInput.BaseStream.FlushAsync();
        }
        finally
        {
            CloseInput();
        }
    }

    private async Task PumpErrorsAsync(Stream stream)
    {
        var buffer = new byte[4096];
        while (await stream.ReadAsync(buffer) is var read and > 0)
        {
            _errors.Append(buffer.AsSpan(0, read));
        }
    }
}
