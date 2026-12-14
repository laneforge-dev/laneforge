using Laneforge.Common.Abstraction.Errors;
using Laneforge.Common.Errors;

namespace Laneforge.Common.UnitTests.Errors;

public sealed class LaneforgeExceptionTests
{
    [Fact]
    public void Exception_exposes_error_contract()
    {
        ILaneforgeException exception = new TestLaneforgeException();

        exception.Kind.Should().Be(LaneforgeErrorKind.Conflict);
        exception.Title.Should().Be("Conflict");
        exception.ErrorCode.Should().Be("Test.Conflict");
    }
}
