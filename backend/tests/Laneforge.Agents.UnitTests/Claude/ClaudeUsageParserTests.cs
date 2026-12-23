using Laneforge.Agents.Claude.UsageLimits;
using Laneforge.Testing.Files;

namespace Laneforge.Agents.UnitTests.Claude;

public sealed class ClaudeUsageParserTests
{
    [Fact]
    public void Report_maps_session_week_and_model_windows()
    {
        var parsed = ClaudeUsageParser.Parse(Golden.Text("ClaudeCode/usage-2.1.337.jsonl"));

        parsed.ConsumedModelUsage.Should().BeFalse();
        parsed.Reading.State.Should().Be(UsageLimitState.Available);
        parsed.Reading.Windows.Select(window => (window.Id, window.Kind, window.UsedPercent)).Should().Equal(
            ("claude:session", UsageLimitWindowKind.Session, 36d),
            ("claude:weekly", UsageLimitWindowKind.Weekly, 40d),
            ("claude:weekly:Fable", UsageLimitWindowKind.WeeklyModel, 0d));
        parsed.Reading.Windows[0].ResetsAt.Should().NotBeNull();
    }

    [Fact]
    public void Text_is_used_when_the_report_is_missing()
    {
        var reading = ClaudeUsageParser.Parse("""{"type":"result","is_error":false,"result":"Current session: 36% used\nCurrent week (all models): 100% used\nCurrent week (Fable): 2.5% used"}""").Reading;

        reading.Windows.Select(window => window.UsedPercent).Should().Equal(36, 100, 2.5);
        reading.Windows[2].Scope.Should().Be("Fable");
    }

    [Theory]
    [InlineData("""{"type":"result","result":"Current session: 1% used","total_cost_usd":0.02}""")]
    [InlineData("""{"type":"result","result":"hi","usage":{"input_tokens":4000,"output_tokens":20}}""")]
    [InlineData("""{"type":"result","result":"hi","modelUsage":{"m":{"costUSD":0}}}""")]
    public void Reads_that_use_a_model_are_reported_as_consumed(string output)
    {
        var parsed = ClaudeUsageParser.Parse(output);

        parsed.ConsumedModelUsage.Should().BeTrue();
        parsed.Reading.State.Should().Be(UsageLimitState.Unavailable);
        parsed.Reading.Windows.Should().BeEmpty();
    }

    [Theory]
    [InlineData("", UsageLimitState.Unavailable)]
    [InlineData("""{"type":"result","is_error":true,"result":"Not logged in · Please run /login"}""", UsageLimitState.SignedOut)]
    [InlineData("""{"type":"result","is_error":true,"result":"Rate limit reached"}""", UsageLimitState.RateLimited)]
    [InlineData("""{"type":"result","is_error":true,"result":"boom"}""", UsageLimitState.Unavailable)]
    [InlineData("""{"type":"result","is_error":false,"result":"A new format"}""", UsageLimitState.Unsupported)]
    [InlineData("""{"type":"system","subtype":"init","apiKeySource":"ANTHROPIC_API_KEY"}""", UsageLimitState.ApiKey)]
    public void States_without_windows(string output, UsageLimitState state) =>
        ClaudeUsageParser.Parse(output).Reading.State.Should().Be(state);

    [Theory]
    [InlineData("""{"type":"result","is_error":true,"result":"Claude AI usage limit reached|1766156400"}""")]
    [InlineData("""{"type":"result","is_error":true,"result":"You've hit your session limit · resets 3:10pm (Europe/Berlin)"}""")]
    public void A_reached_limit_is_a_valid_reading_not_a_failure(string output)
    {
        var reading = ClaudeUsageParser.Parse(output).Reading;

        reading.State.Should().Be(UsageLimitState.Available);
        reading.LimitReached.Should().BeTrue();
        reading.Windows.Should().BeEmpty();
    }
}
