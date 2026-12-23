using Laneforge.App.Workspaces.Lanes;

namespace Laneforge.App.UnitTests.Workspaces;

public sealed class LaneNameRulesTests
{
    [Theory]
    [InlineData("feature", true)]
    [InlineData("Auth session refactor", true)]
    [InlineData("  Trimmed  ", true)]
    [InlineData("Fix: login / redirect (ß)", true)]
    [InlineData("main", false)]
    [InlineData(" Main ", false)]
    [InlineData("", false)]
    [InlineData("   ", false)]
    [InlineData("line\nbreak", false)]
    public void Names_are_free_single_line_text_and_not_main(string name, bool valid) =>
        LaneNameRules.IsValid(name).Should().Be(valid);

    [Fact]
    public void Names_longer_than_80_characters_are_rejected()
    {
        LaneNameRules.IsValid(new string('a', 80)).Should().BeTrue();
        LaneNameRules.IsValid(new string('a', 81)).Should().BeFalse();
        LaneNameRules.IsValid($"  {new string('a', 80)}  ").Should().BeTrue();
    }

    [Fact]
    public void Shorten_cuts_long_titles_and_flattens_line_breaks()
    {
        LaneNameRules.Shorten(new string('a', 100)).Should().HaveLength(80);
        LaneNameRules.Shorten(" one\ntwo ").Should().Be("one two");
    }
}
