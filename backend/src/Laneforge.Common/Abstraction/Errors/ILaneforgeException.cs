using Laneforge.Common.Errors;

namespace Laneforge.Common.Abstraction.Errors;

public interface ILaneforgeException
{
    LaneforgeErrorKind Kind { get; }
    string Title { get; }
    string ErrorCode { get; }
    IReadOnlyDictionary<string, string> Values { get; }
}
