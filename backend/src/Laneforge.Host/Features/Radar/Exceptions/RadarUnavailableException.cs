using System.Net;

namespace Laneforge.Host.Features.Radar.Exceptions;

internal sealed class RadarUnavailableException(string message)
    : LaneforgeException("Radar unavailable", message, ErrorCodes.RadarUnavailable, HttpStatusCode.Conflict);
