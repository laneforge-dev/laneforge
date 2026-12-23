using Laneforge.App.Tasks.Models;

namespace Laneforge.App.UnitTests.Tasks;

public sealed class TaskChecklistTests
{
    private const string Markdown = "Intro\n- [ ] first\n  * [x] second\n+ [X] third\n- [y] not an item\n-[ ] not an item\n- [ ]\n- [ ]   \n```\n- [ ] inside a fence\n```\n\t- [ ] tabbed\n1. [ ] numbered";

    [Fact]
    public void Count_counts_dash_star_and_plus_items_outside_code_fences()
    {
        TaskChecklist.Count(Markdown).Should().Be(new TaskChecklistCount(2, 4));
    }

    [Fact]
    public void Count_of_empty_text_is_zero()
    {
        TaskChecklist.Count("").Should().Be(new TaskChecklistCount(0, 0));
    }

    [Fact]
    public void Items_without_text_are_not_items()
    {
        TaskChecklist.Count("- [ ]\n- [x] \n- [ ] real").Should().Be(new TaskChecklistCount(0, 1));
    }

    [Fact]
    public void A_fence_closes_only_with_the_same_marker_of_at_least_the_same_length()
    {
        const string text = "~~~~\n```\n- [ ] still fenced\n~~~\n- [ ] still fenced\n~~~~\n- [ ] after";

        TaskChecklist.Count(text).Should().Be(new TaskChecklistCount(0, 1));
    }

    [Theory]
    [InlineData(0, true, "- [x] first")]
    [InlineData(1, false, "  * [ ] second")]
    [InlineData(3, true, "\t- [x] tabbed")]
    public void TrySet_changes_only_the_addressed_item(int index, bool isChecked, string expectedLine)
    {
        TaskChecklist.TrySet(Markdown, index, isChecked, out var updated).Should().BeTrue();

        updated.Split('\n').Should().Contain(expectedLine);
        updated.Split('\n').Should().Contain("- [ ] inside a fence");
        updated.Length.Should().Be(Markdown.Length);
    }

    [Fact]
    public void TrySet_to_the_current_state_returns_the_same_text()
    {
        TaskChecklist.TrySet(Markdown, 1, true, out var updated).Should().BeTrue();

        updated.Should().BeSameAs(Markdown);
    }

    [Fact]
    public void TrySet_out_of_range_fails()
    {
        TaskChecklist.TrySet(Markdown, 4, true, out _).Should().BeFalse();
    }

    [Fact]
    public void Windows_line_endings_are_kept()
    {
        TaskChecklist.TrySet("- [ ] a\r\n- [ ] b\r\n", 1, true, out var updated).Should().BeTrue();

        updated.Should().Be("- [ ] a\r\n- [x] b\r\n");
    }
}
