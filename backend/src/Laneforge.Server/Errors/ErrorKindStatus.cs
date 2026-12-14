namespace Laneforge.Server.Errors;

internal static class ErrorKindStatus
{
    public static int Of(LaneforgeErrorKind kind) => kind switch
    {
        LaneforgeErrorKind.Invalid => StatusCodes.Status400BadRequest,
        LaneforgeErrorKind.NotFound => StatusCodes.Status404NotFound,
        LaneforgeErrorKind.Conflict => StatusCodes.Status409Conflict,
        LaneforgeErrorKind.Unavailable => StatusCodes.Status503ServiceUnavailable,
        LaneforgeErrorKind.Failed => StatusCodes.Status502BadGateway,
        _ => StatusCodes.Status500InternalServerError
    };
}
