using Laneforge.App.Tasks.Models;
using Laneforge.App.Workspaces.Repositories.TaskPrefixes;

namespace Laneforge.App.UnitTests.Workspaces;

public sealed class TaskPrefixRulesTests
{
    [Theory]
    [InlineData(" web2 ", "WEB2")]
    [InlineData("api", "API")]
    [InlineData(null, "")]
    public void Normalize_trims_and_upper_cases(string? input, string expected)
    {
        TaskPrefixRules.Normalize(input).Should().Be(expected);
    }

    [Theory]
    [InlineData("AB", true)]
    [InlineData("WEB123", true)]
    [InlineData("A", false)]
    [InlineData("TOOLONG", false)]
    [InlineData("WE-B", false)]
    [InlineData("web", false)]
    [InlineData("", false)]
    public void IsValid_accepts_2_to_6_uppercase_letters_or_digits(string prefix, bool expected)
    {
        TaskPrefixRules.IsValid(prefix).Should().Be(expected);
    }

    [Fact]
    public void Key_uses_the_prefix_of_the_task_and_is_absent_without_one()
    {
        TaskKey.Compose("UI", 3).Should().Be("UI-3");
        TaskKey.Compose(null, 3).Should().BeNull();
        TaskKey.Compose("", 3).Should().BeNull();
    }
}
