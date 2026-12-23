using Laneforge.Common.Abstraction.Errors;

namespace Laneforge.Common.Errors;

public abstract class LaneforgeException(
    LaneforgeErrorKind kind,
    string title,
    string errorCode,
    string message,
    Exception? innerException = null) : Exception(message, innerException), ILaneforgeException
{
    public LaneforgeErrorKind Kind { get; } = kind;
    public string Title { get; } = title;
    public string ErrorCode { get; } = errorCode;
    public virtual IReadOnlyDictionary<string, string> Values => ErrorValues.Empty;
}
