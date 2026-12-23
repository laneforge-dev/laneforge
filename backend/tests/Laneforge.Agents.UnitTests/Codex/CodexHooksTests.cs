using System.Buffers;
using System.Text;
using Laneforge.Agents.Codex.Hooks;

namespace Laneforge.Agents.UnitTests.Codex;

public sealed class CodexHooksTests
{
    private readonly CodexHooks _hooks = new(null!, null!);

    [Theory]
    [InlineData(AgentHookKind.Wait)]
    [InlineData(AgentHookKind.PermissionRequest)]
    [InlineData(AgentHookKind.Activity)]
    [InlineData(AgentHookKind.PreToolUse)]
    public void Unsupported_kinds_throw(AgentHookKind kind)
    {
        _hooks.Describe(kind).Supported.Should().BeFalse();
        ((Action)(() => _hooks.Parse(kind, "{}"u8.ToArray()))).Should().Throw<AgentHookUnsupportedException>();
    }

    [Fact]
    public void Stop_parses_session_and_continues_with_block()
    {
        var request = _hooks.Parse(AgentHookKind.Stop, """{"session_id":"s1","cwd":"/repo","stop_hook_active":true}"""u8.ToArray());

        var stopped = request.Should().BeOfType<TurnStoppedHookRequest>().Which;
        stopped.ExternalSessionId.Should().Be("s1");
        stopped.AlreadyContinued.Should().BeTrue();
        var output = new ArrayBufferWriter<byte>();
        _hooks.Format(request, new ContinueHookResult("next"), output);
        Encoding.UTF8.GetString(output.WrittenSpan).Should().Be("""{"decision":"block","reason":"next"}""");
    }

    [Fact]
    public void Missing_session_is_ignored() =>
        _hooks.Parse(AgentHookKind.SessionEnd, """{"cwd":"/repo"}"""u8.ToArray()).Should().BeOfType<IgnoredHookRequest>();

    [Fact]
    public void Invalid_payload_throws() =>
        ((Action)(() => _hooks.Parse(AgentHookKind.SessionStart, "nope"u8.ToArray()))).Should().Throw<AgentHookPayloadException>();

    [Fact]
    public void Session_start_default_writes_share_file_hint()
    {
        var request = _hooks.Parse(AgentHookKind.SessionStart, """{"session_id":"s1"}"""u8.ToArray());
        var output = new ArrayBufferWriter<byte>();

        _hooks.Format(request, new DefaultHookResult(), output);

        Encoding.UTF8.GetString(output.WrittenSpan).Should().Contain("share_file");
    }
}
