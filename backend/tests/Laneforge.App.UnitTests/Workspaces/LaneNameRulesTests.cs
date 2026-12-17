using Laneforge.App.Workspaces.Lanes;

namespace Laneforge.App.UnitTests.Workspaces;

public sealed class LaneNameRulesTests
{
    [Theory]
    [InlineData("feature", true)]
    [InlineData("fix-123", true)]
    [InlineData("1st", true)]
    [InlineData("main", false)]
    [InlineData("Main", false)]
    [InlineData("", false)]
    [InlineData("-leading", false)]
    [InlineData("Upper", false)]
    [InlineData("with space", false)]
    [InlineData("with/slash", false)]
    public void Names_are_lowercase_slugs_and_not_main(string name, bool valid) =>
        LaneNameRules.IsValid(name).Should().Be(valid);

    [Fact]
    public void Names_longer_than_64_characters_are_rejected()
    {
        LaneNameRules.IsValid(new string('a', 64)).Should().BeTrue();
        LaneNameRules.IsValid(new string('a', 65)).Should().BeFalse();
    }
}
