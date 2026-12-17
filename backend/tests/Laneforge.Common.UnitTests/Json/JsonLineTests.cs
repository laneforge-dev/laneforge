using Laneforge.Common.Json;

namespace Laneforge.Common.UnitTests.Json;

public sealed class JsonLineTests
{
    [Fact]
    public void TryRead_accepts_objects_and_rejects_other_lines()
    {
        JsonLine.TryRead(" {\"Name\":\"lane\"} \r\n"u8, TestJsonContext.Default.TestJsonModel, out var model).Should().BeTrue();
        model!.Name.Should().Be("lane");
        JsonLine.TryRead(" \r\n"u8, TestJsonContext.Default.TestJsonModel, out _).Should().BeFalse();
        JsonLine.TryRead("[]"u8, TestJsonContext.Default.TestJsonModel, out _).Should().BeFalse();
        JsonLine.TryRead("broken"u8, TestJsonContext.Default.TestJsonModel, out _).Should().BeFalse();
    }
}
