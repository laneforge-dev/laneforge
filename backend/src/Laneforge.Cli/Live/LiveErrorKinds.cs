using System.Net;

namespace Laneforge.Cli.Live;

internal static class LiveErrorKinds
{
    public static LaneforgeErrorKind Of(HttpStatusCode status) => status switch
    {
        HttpStatusCode.BadRequest => LaneforgeErrorKind.Invalid,
        HttpStatusCode.NotFound => LaneforgeErrorKind.NotFound,
        HttpStatusCode.Conflict => LaneforgeErrorKind.Conflict,
        HttpStatusCode.ServiceUnavailable => LaneforgeErrorKind.Unavailable,
        _ => LaneforgeErrorKind.Failed
    };
}
