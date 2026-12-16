using System.Text;
using Laneforge.Agents.Claude.Observed;
using Laneforge.Agents.Common.Messages;

namespace Laneforge.Agents.UnitTests.Claude;

public sealed class ClaudeObservedParserTests
{
    private const string Prompt = """{"type":"user","sessionId":"s","cwd":"/repo","gitBranch":"main","message":{"role":"user","content":"fix the bug"}}""";
    private const string Answer = """{"type":"assistant","sessionId":"s","cwd":"/repo","message":{"id":"m1","content":[{"type":"text","text":"done"}],"stop_reason":"end_turn"}}""";

    [Fact]
    public void Transcript_reads_session_prompt_text_and_completion()
    {
        var state = new ClaudeObservedState();

        var events = Parse(state, Prompt, Answer);

        state.SessionId.Should().Be("s");
        state.Cwd.Should().Be("/repo");
        state.Branch.Should().Be("main");
        state.Turn.Should().Be(ObservedTurn.Completed);
        events[0].Should().Be(new PromptSent("fix the bug", []));
        events[1].Should().BeOfType<TextReceived>().Which.Text.Should().Be("done");
    }

    [Theory]
    [InlineData("""{"type":"user","sessionId":"s","message":{"role":"user","content":[{"type":"text","text":"[Request interrupted by user]"}]}}""")]
    [InlineData("""{"type":"user","sessionId":"s","message":{"role":"user","content":"[Request interrupted by user for tool use]"}}""")]
    [InlineData("""{"type":"assistant","sessionId":"s","isApiErrorMessage":true,"message":{"id":"m","content":[{"type":"text","text":"API Error: 500"}],"stop_reason":"stop_sequence"}}""")]
    [InlineData("""{"type":"assistant","sessionId":"s","message":{"id":"m","content":[{"type":"text","text":"no"}],"stop_reason":"refusal"}}""")]
    public void Interrupts_api_errors_and_refusals_abort_the_turn(string line)
    {
        var state = new ClaudeObservedState();

        var events = Parse(state, Prompt, line);

        state.Turn.Should().Be(ObservedTurn.Aborted);
        events.OfType<PromptSent>().Should().ContainSingle();
    }

    [Theory]
    [InlineData(Prompt)]
    [InlineData("""{"type":"assistant","sessionId":"s","message":{"id":"m2","content":[{"type":"tool_use","id":"t1","name":"Bash","input":{"command":"ls"}}],"stop_reason":"tool_use"}}""")]
    [InlineData("""{"type":"user","sessionId":"s","message":{"role":"user","content":[{"type":"tool_result","tool_use_id":"t1","content":"ok"}]}}""")]
    public void New_activity_reopens_a_completed_turn(string line)
    {
        var state = new ClaudeObservedState();

        Parse(state, Prompt, Answer, line);

        state.Turn.Should().Be(ObservedTurn.Open);
    }

    [Theory]
    [InlineData("""{"type":"user","sessionId":"s","isMeta":true,"message":{"role":"user","content":"context"}}""")]
    [InlineData("""{"type":"user","sessionId":"s","isSidechain":true,"message":{"role":"user","content":"subagent"}}""")]
    [InlineData("""{"type":"custom-title","sessionId":"s","customTitle":"Bugfix"}""")]
    public void Lines_without_activity_keep_the_turn(string line)
    {
        var state = new ClaudeObservedState();

        Parse(state, Prompt, Answer, line);

        state.Turn.Should().Be(ObservedTurn.Completed);
    }

    [Fact]
    public void Queued_messages_from_a_hook_become_prompts()
    {
        var state = new ClaudeObservedState();
        var content = System.Text.Json.JsonEncodedText.Encode("Stop hook feedback:\n" + LiveMessageMarker.Format(["one", "two"]));

        var events = Parse(state, Prompt, Answer, $$$"""{"type":"user","sessionId":"s","isMeta":true,"message":{"role":"user","content":"{{{content}}}"}}""");

        events.OfType<PromptSent>().Select(prompt => prompt.Text).Should().Equal("fix the bug", "one", "two");
        state.Turn.Should().Be(ObservedTurn.Open);
    }

    private static List<AgentEvent> Parse(ClaudeObservedState state, params string[] lines)
    {
        var events = new List<AgentEvent>();
        foreach (var line in lines)
        {
            new ClaudeObservedLineParser().Parse(Encoding.UTF8.GetBytes(line), state, events);
        }

        return events;
    }
}
