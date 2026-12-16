namespace Laneforge.Git.Process;

internal sealed class GitOutput(ProcessResult result) : IDisposable
{
    public int ExitCode => result.ExitCode;

    public bool TimedOut => result.TimedOut;

    public bool Truncated => result.Truncated;

    public ReadOnlySpan<byte> Span => result.Output.WrittenSpan;

    public ReadOnlyMemory<byte> Memory => result.Output.Written;

    public IPooledBuffer<byte> Buffer => result.Output;

    public string StandardError => result.StandardError;

    public bool IsAccepted(GitExitCodes accepted) => !result.TimedOut && (result.Truncated || GitErrors.IsAccepted(accepted, ExitCode));

    public string TrimmedText() => GitText.DecodeTrimmed(Span);

    public void Dispose() => result.Dispose();
}
