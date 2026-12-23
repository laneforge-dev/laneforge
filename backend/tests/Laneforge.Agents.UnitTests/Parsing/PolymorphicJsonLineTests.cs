using System.Text;
using Laneforge.Agents.Claude.Parsing;
using Laneforge.Agents.Claude.Protocol.Transcript;
using Laneforge.Agents.Codex.Parsing;
using Laneforge.Agents.Codex.Protocol.Rollout;
using Laneforge.Common.Json;

namespace Laneforge.Agents.UnitTests.Parsing;

public sealed class PolymorphicJsonLineTests
{
    private static readonly PolymorphicJsonLine<ClaudeTranscriptEntry> Claude = new(ClaudeJsonContext.Default.ClaudeTranscriptEntry);
    private static readonly PolymorphicJsonLine<CodexRolloutLine> Codex = new(CodexJsonContext.Default.CodexRolloutLine);

    [Theory]
    [InlineData("""{"type":"assistant","sessionId":"s","message":{"id":"m","content":[]}}""")]
    [InlineData("""{"parentUuid":null,"sessionId":"s","message":{"id":"m","content":[]},"type":"assistant"}""")]
    public void A_known_kind_reads_as_its_derived_type_wherever_the_type_is(string line)
    {
        Claude.TryRead(Encoding.UTF8.GetBytes(line), out var entry).Should().BeTrue();

        entry.Should().BeOfType<ClaudeTranscriptAssistant>().Which.SessionId.Should().Be("s");
    }

    [Fact]
    public void An_unknown_kind_reads_as_the_base_type_and_keeps_its_fields()
    {
        var line = """{"type":"progress","sessionId":"s","cwd":"/repo","gitBranch":"main"}"""u8;

        Claude.TryRead(line, out var entry).Should().BeTrue();

        entry!.GetType().Should().Be(typeof(ClaudeTranscriptEntry));
        entry.Cwd.Should().Be("/repo");
        entry.GitBranch.Should().Be("main");
    }

    [Fact]
    public void A_line_without_a_type_reads_as_the_base_type()
    {
        Claude.TryRead("""{"sessionId":"s"}"""u8, out var entry).Should().BeTrue();

        entry!.SessionId.Should().Be("s");
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("""{"type":"user","message":""")]
    [InlineData("""{"type":"user","message":{]}""")]
    public void A_broken_line_is_rejected(string line)
    {
        Claude.TryRead(Encoding.UTF8.GetBytes(line), out var entry).Should().BeFalse();

        entry.Should().BeNull();
    }

    [Fact]
    public void A_codex_line_reads_as_its_derived_type()
    {
        var line = """{"timestamp":"2026-01-01T00:00:00Z","type":"session_meta","payload":{"id":"t"}}"""u8;

        Codex.TryRead(line, out var entry).Should().BeTrue();

        entry.Should().BeOfType<CodexRolloutSessionMeta>().Which.Timestamp.Should().Be("2026-01-01T00:00:00Z");
    }
}
