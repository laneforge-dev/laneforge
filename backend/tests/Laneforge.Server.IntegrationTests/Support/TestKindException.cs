namespace Laneforge.Server.IntegrationTests.Support;

internal sealed class TestKindException(LaneforgeErrorKind kind)
    : LaneforgeException(kind, $"Test {kind}", $"Test.{kind}", $"Test failure of kind {kind}.", null);
