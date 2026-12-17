using Laneforge.Common.Errors;

namespace Laneforge.Common.Processes;

public sealed class ProcessStartException(string executable, Exception innerException)
    : LaneforgeException(
        LaneforgeErrorKind.Unavailable,
        "Process could not start",
        CommonErrorCodes.ProcessStartFailed,
        $"'{executable}' could not be started: {innerException.Message}",
        innerException)
{
    public string Executable { get; } = executable;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "executable", executable }, { ErrorValues.Detail, innerException.Message } };
}
