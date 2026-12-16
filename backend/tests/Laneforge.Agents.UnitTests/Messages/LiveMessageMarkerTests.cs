using Laneforge.Agents.Common.Messages;
using Laneforge.Agents.Common.Observed;

namespace Laneforge.Agents.UnitTests.Messages;

public sealed class LiveMessageMarkerTests
{
    [Fact]
    public void One_message_round_trips_with_its_own_separator() =>
        LiveMessageMarker.Extract(LiveMessageMarker.Format(["first\n\n---\n\nstill first"])).Should().Equal("first\n\n---\n\nstill first");

    [Fact]
    public void Several_messages_round_trip_in_order() =>
        LiveMessageMarker.Extract(LiveMessageMarker.Format(["one\n\ntwo", "three"])).Should().Equal("one\n\ntwo", "three");

    [Theory]
    [InlineData("<system-reminder>\n", "\n</system-reminder>")]
    [InlineData("<hook_prompt>", "</hook_prompt>")]
    [InlineData("Stop hook feedback:\n", "\n")]
    public void Wrapping_of_the_agent_is_removed(string before, string after) =>
        LiveMessageMarker.Extract(before + LiveMessageMarker.Format(["continue"]) + after).Should().Equal("continue");

    [Theory]
    [InlineData(null)]
    [InlineData("fix the bug")]
    [InlineData("The user sent this message through Laneforge. What does this text mean?")]
    public void Other_text_contains_no_messages(string? text) =>
        LiveMessageMarker.Extract(text).Should().BeEmpty();

    [Theory]
    [InlineData("fix the bug", true)]
    [InlineData("", false)]
    [InlineData("  <command-name>/clear</command-name>", false)]
    [InlineData("# AGENTS.md instructions for /repo", false)]
    public void Only_texts_of_the_user_are_prompts(string text, bool expected) =>
        ObservedPromptFilter.IsUserPrompt(text).Should().Be(expected);
}
