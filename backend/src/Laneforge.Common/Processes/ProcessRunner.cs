using Laneforge.Common.Abstraction.Memory;
using Laneforge.Common.Abstraction.Processes;
using Microsoft.Extensions.Options;

namespace Laneforge.Common.Processes;

[SingletonService(typeof(IProcessRunner))]
internal sealed class ProcessRunner(
    ProcessStarter starter,
    IBufferPool pool,
    IOptions<ProcessOptions> options,
    TimeProvider time) : IProcessRunner
{
    public async Task<ProcessResult> RunAsync(ProcessRequest request, CancellationToken cancellationToken)
    {
        if (request.Launch is not ProcessLaunch.Attached)
        {
            throw new ArgumentException("RunAsync only supports attached processes.", nameof(request));
        }

        await using var process = starter.Start(request, options.Value, pool);
        using var timeout = request.Timeout is { } limit ? new CancellationTokenSource(limit, time) : null;
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeout?.Token ?? CancellationToken.None);
        var output = pool.Rent<byte>(4096);
        try
        {
            if (request.Input.IsEmpty)
            {
                process.CloseInput();
            }

            if (request.RawOutput)
            {
                if (await process.ReadAllAsync(output, request.MaxOutputBytes, linked.Token))
                {
                    return new ProcessResult(-1, output, process.StandardErrorTail, false, truncated: true);
                }
            }
            else
            {
                await foreach (var line in process.ReadLinesAsync(linked.Token))
                {
                    using (line)
                    {
                        output.Append(line.WrittenSpan);
                        output.Append("\n"u8);
                    }
                }
            }

            var exitCode = await process.WaitForExitAsync(linked.Token);
            return new ProcessResult(exitCode, output, process.StandardErrorTail, false);
        }
        catch (OperationCanceledException) when (timeout?.IsCancellationRequested == true && !cancellationToken.IsCancellationRequested)
        {
            return new ProcessResult(-1, output, process.StandardErrorTail, true);
        }
        catch
        {
            output.Dispose();
            throw;
        }
    }

    public IRunningProcess Start(ProcessRequest request) => starter.Start(request, options.Value, pool);
}
