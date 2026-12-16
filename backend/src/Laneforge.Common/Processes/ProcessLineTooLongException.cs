using Laneforge.Common.Errors;

namespace Laneforge.Common.Processes;

public sealed class ProcessLineTooLongException(string executable, int maxLineBytes)
    : LaneforgeException(
        LaneforgeErrorKind.Failed,
        "Process output line too long",
        CommonErrorCodes.ProcessLineTooLong,
        $"'{executable}' wrote a line longer than {maxLineBytes} bytes.")
{
    public string Executable { get; } = executable;
    public int MaxLineBytes { get; } = maxLineBytes;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "executable", executable }, { "maxLineBytes", maxLineBytes } };
}
