using Laneforge.Common.Errors;

namespace Laneforge.Common.UnitTests.Errors;

internal sealed class TestLaneforgeException()
    : LaneforgeException(LaneforgeErrorKind.Conflict, "Conflict", "Test.Conflict", "message");
