using Laneforge.Agents.Models.Events;
using Laneforge.Common.Abstraction.Errors;

namespace Laneforge.App.Mappers;

internal static partial class Mapper
{
    public static ErrorRaised MapError(Exception exception)
    {
        if (exception is not ILaneforgeException known)
        {
            return new ErrorRaised(ErrorCodes.UnexpectedError, exception.Message);
        }

        var values = new ErrorValues(known.Values);
        values.Remove(ErrorValues.Detail, out var detail);
        return new ErrorRaised(known.ErrorCode, detail, values.Count == 0 ? null : values);
    }
}
