using Laneforge.App.Events;

namespace Laneforge.App.UnitTests.Events;

public sealed class ClientEventIdTests
{
    [Fact]
    public void Format_and_TryParse_round_trip()
    {
        var id = ClientEventId.Format("abcd1234", 42);

        id.Should().Be("abcd1234-42");
        ClientEventId.TryParse(id, "abcd1234", out var sequence).Should().BeTrue();
        sequence.Should().Be(42);
    }

    [Fact]
    public void TryParse_rejects_another_epoch()
    {
        ClientEventId.TryParse("ffff0000-42", "abcd1234", out _).Should().BeFalse();
    }

    [Theory]
    [InlineData("")]
    [InlineData("abcd1234")]
    [InlineData("abcd1234-")]
    [InlineData("abcd1234-x")]
    [InlineData("abcd1234--1")]
    [InlineData("abcd1234-0")]
    [InlineData("abcd1234:5")]
    public void TryParse_rejects_garbage(string value)
    {
        ClientEventId.TryParse(value, "abcd1234", out _).Should().BeFalse();
    }
}
