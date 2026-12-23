using System.Buffers;
using System.Text;
using System.Text.Json;
using Laneforge.Agents.Claude.Hooks;

namespace Laneforge.Agents.UnitTests.Claude;

public sealed class ClaudeHooksTests
{
    private const string Permission =
        """{"session_id":"s1","cwd":"/repo","tool_name":"Bash","tool_input":{"command":"ls"},"permission_suggestions":[{"type":"addRules","behavior":"allow","destination":"localSettings"}]}""";

    private readonly ClaudeHooks _hooks = new(null!, null!);

    [Theory]
    [InlineData(AgentHookKind.SessionStart, typeof(SessionStartedHookRequest))]
    [InlineData(AgentHookKind.SessionEnd, typeof(SessionEndedHookRequest))]
    [InlineData(AgentHookKind.Stop, typeof(TurnStoppedHookRequest))]
    [InlineData(AgentHookKind.Wait, typeof(WaitingHookRequest))]
    public void Lifecycle_hooks_carry_the_session(AgentHookKind kind, Type expected)
    {
        Parse(kind, """{"session_id":"s1","cwd":"/repo"}""").Should().BeOfType(expected);
        Parse(kind, """{"cwd":"/repo"}""").Should().BeOfType<IgnoredHookRequest>();
        ((Action)(() => Parse(kind, "nope"))).Should().Throw<AgentHookPayloadException>();
    }

    [Fact]
    public void Stop_reports_an_earlier_continuation_and_blocks_with_the_next_prompt()
    {
        var request = Parse(AgentHookKind.Stop, """{"session_id":"s1","stop_hook_active":true}""");

        request.Should().BeOfType<TurnStoppedHookRequest>().Which.AlreadyContinued.Should().BeTrue();
        Format(request, new ContinueHookResult("next")).Should().Be("""{"decision":"block","reason":"next"}""");
        Format(request, new DefaultHookResult()).Should().BeEmpty();
    }

    [Fact]
    public void Wait_prints_the_next_prompt_as_text() =>
        Format(Parse(AgentHookKind.Wait, """{"session_id":"s1"}"""), new ContinueHookResult("next")).Should().Be("next");

    [Fact]
    public void Permission_is_answered_with_session_rules()
    {
        var request = Parse(AgentHookKind.PermissionRequest, Permission).Should().BeOfType<InputRequestedHookRequest>().Which;

        request.Request.Action.Should().Be(PendingInputAction.RunCommand);
        using var output = JsonDocument.Parse(Format(request, new AnswerHookResult(new PendingInputAnswer(PendingInputDecision.AllowForSession, null, null, new Dictionary<string, string>()))));
        var decision = output.RootElement.GetProperty("hookSpecificOutput").GetProperty("decision");
        decision.GetProperty("behavior").GetString().Should().Be("allow");
        decision.GetProperty("updatedPermissions")[0].GetProperty("destination").GetString().Should().Be("session");
    }

    [Theory]
    [InlineData("""{"session_id":"s1","tool_input":{"command":"ls"}}""")]
    [InlineData("""{"session_id":"s1","tool_name":"Bash"}""")]
    [InlineData("""{"session_id":"s1","tool_name":"AskUserQuestion","tool_input":{"questions":[]}}""")]
    public void Incomplete_permissions_stay_in_the_terminal(string payload) =>
        Parse(AgentHookKind.PermissionRequest, payload).Should().BeOfType<IgnoredHookRequest>();

    [Theory]
    [InlineData("PostToolUse")]
    [InlineData("PostToolUseFailure")]
    [InlineData("PermissionDenied")]
    public void Tool_activity_matches_the_open_permission(string name)
    {
        var requested = (InputRequestedHookRequest)Parse(AgentHookKind.PermissionRequest, Permission);

        var resolved = Parse(AgentHookKind.Activity, $$$"""{"session_id":"s1","hook_event_name":"{{{name}}}","tool_name":"Bash","tool_input":{"command":"ls"}}""")
            .Should().BeOfType<ToolResolvedHookRequest>().Which;

        resolved.InputFingerprint.Should().Be(requested.InputFingerprint);
    }

    [Theory]
    [InlineData("UserPromptSubmit", PendingInputStatus.AnsweredElsewhere)]
    [InlineData("Stop", PendingInputStatus.AnsweredElsewhere)]
    [InlineData("SessionEnd", PendingInputStatus.SessionEnded)]
    public void Turn_activity_closes_open_inputs(string name, PendingInputStatus status) =>
        Parse(AgentHookKind.Activity, $$$"""{"session_id":"s1","hook_event_name":"{{{name}}}"}""")
            .Should().BeOfType<InputsClosedHookRequest>().Which.Status.Should().Be(status);

    [Fact]
    public void Server_questions_open_and_close_under_the_same_id()
    {
        var opened = Parse(AgentHookKind.Activity, """{"session_id":"s1","hook_event_name":"Elicitation","mcp_server_name":"db","message":"Name?"}""").Should().BeOfType<NoticeOpenedHookRequest>().Which;
        var closed = Parse(AgentHookKind.Activity, """{"session_id":"s1","hook_event_name":"ElicitationResult","mcp_server_name":"db"}""").Should().BeOfType<NoticeClosedHookRequest>().Which;

        opened.Request.Kind.Should().Be(PendingInputKind.Elicitation);
        closed.NoticeId.Should().Be(opened.Request.RequestId);
    }

    private AgentHookRequest Parse(AgentHookKind kind, string payload) => _hooks.Parse(kind, Encoding.UTF8.GetBytes(payload));

    private string Format(AgentHookRequest request, AgentHookResult result)
    {
        var output = new ArrayBufferWriter<byte>();
        _hooks.Format(request, result, output);
        return Encoding.UTF8.GetString(output.WrittenSpan);
    }
}
