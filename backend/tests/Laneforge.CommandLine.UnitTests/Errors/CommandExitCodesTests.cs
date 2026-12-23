namespace Laneforge.CommandLine.UnitTests.Errors;

public sealed class CommandExitCodesTests
{
    [Theory]
    [InlineData(LaneforgeErrorKind.Invalid, 2)]
    [InlineData(LaneforgeErrorKind.Unavailable, 3)]
    [InlineData(LaneforgeErrorKind.NotFound, 1)]
    [InlineData(LaneforgeErrorKind.Conflict, 1)]
    [InlineData(LaneforgeErrorKind.Failed, 1)]
    public void Exit_codes_follow_the_error_kind(LaneforgeErrorKind kind, int exitCode) =>
        CommandExitCodes.Of(kind).Should().Be(exitCode);

    [Fact]
    public void Usage_errors_use_the_sysexits_code() =>
        CommandExitCodes.Usage.Should().Be(64);
}
