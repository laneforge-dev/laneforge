using Laneforge.BenchmarkReport.Rendering;

namespace Laneforge.BenchmarkReport.UnitTests.Rendering;

public sealed class IndicatorTests
{
    [Theory]
    [InlineData(100, 94, "✅")]
    [InlineData(100, 95, "➖")]
    [InlineData(100, 105, "➖")]
    [InlineData(100, 106, "❌")]
    [InlineData(0, 0, "➖")]
    [InlineData(0, 10, "❌")]
    public void Change_uses_a_five_percent_band(double before, double after, string expected) =>
        Indicator.Change(before, after).Should().Be(expected);

    [Theory]
    [InlineData(49, "🟢")]
    [InlineData(50, "🟡")]
    [InlineData(100, "🟡")]
    [InlineData(101, "🔴")]
    public void Target_compares_with_half_and_full_target(double after, string expected) =>
        Indicator.Target(after, 100).Should().Be(expected);
}
