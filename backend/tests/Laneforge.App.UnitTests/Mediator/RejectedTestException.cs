using Laneforge.Common.Errors;

namespace Laneforge.App.UnitTests.Mediator;

public sealed class RejectedTestException()
    : LaneforgeException(LaneforgeErrorKind.Conflict, "Rejected", "Test.Rejected", "Rejected by test.", null);
