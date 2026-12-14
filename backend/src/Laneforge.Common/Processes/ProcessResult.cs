using Laneforge.Common.Abstraction.Memory;

namespace Laneforge.Common.Processes;

public sealed class ProcessResult(
    int exitCode,
    IPooledBuffer<byte> output,
    string standardError,
    bool timedOut) : IDisposable
{
    public int ExitCode { get; } = exitCode;
    public IPooledBuffer<byte> Output { get; } = output;
    public string StandardError { get; } = standardError;
    public bool TimedOut { get; } = timedOut;
    public bool Succeeded => ExitCode == 0 && !TimedOut;
    public void Dispose() => Output.Dispose();
}
