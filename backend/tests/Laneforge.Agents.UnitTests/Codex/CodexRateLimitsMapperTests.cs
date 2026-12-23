using System.Text.Json;
using Laneforge.Agents.Codex.Parsing;
using Laneforge.Agents.Codex.UsageLimits;

namespace Laneforge.Agents.UnitTests.Codex;

public sealed class CodexRateLimitsMapperTests
{
    [Fact]
    public void Read_result_maps_main_and_other_limits()
    {
        var result = JsonSerializer.Deserialize(
            """
            {"rateLimits":{"limitId":"codex","planType":"pro","primary":{"usedPercent":10,"windowDurationMins":300,"resetsAt":1796673662},"secondary":{"usedPercent":20,"windowDurationMins":10080}},
             "rateLimitsByLimitId":{"codex":{"limitId":"codex"},"gpt-5-high":{"limitName":"GPT-5 high","primary":{"usedPercent":30,"windowDurationMins":10080}}}}
            """,
            CodexJsonContext.Default.RateLimitsReadResult);

        var reading = CodexRateLimitsMapper.FromResult(result);

        reading.State.Should().Be(UsageLimitState.Available);
        reading.Plan.Should().Be("pro");
        reading.Windows.Select(window => window.Id).Should().Equal("codex:session", "codex:weekly", "gpt-5-high:primary");
        reading.Windows[0].Kind.Should().Be(UsageLimitWindowKind.Session);
        reading.Windows[1].Kind.Should().Be(UsageLimitWindowKind.Weekly);
        reading.Windows[1].Label.Should().Be("Weekly");
        reading.Windows[2].Kind.Should().Be(UsageLimitWindowKind.WeeklyModel);
        reading.Windows[2].Scope.Should().Be("GPT-5 high");
        reading.Windows[2].Label.Should().Be("Weekly · GPT-5 high");
    }

    [Fact]
    public void An_update_with_only_a_weekly_primary_window_updates_the_weekly_window()
    {
        var update = JsonSerializer.Deserialize(
            """{"rateLimits":{"limitId":"codex","primary":{"usedPercent":8,"windowDurationMins":10080,"resetsAt":1796673662}}}""",
            CodexJsonContext.Default.RateLimitsUpdatedNotification);

        var reading = CodexRateLimitsMapper.FromUpdate(update!.RateLimits)!;

        var window = reading.Windows.Should().ContainSingle().Subject;
        window.Id.Should().Be("codex:weekly");
        window.Kind.Should().Be(UsageLimitWindowKind.Weekly);
        window.UsedPercent.Should().Be(8);
    }

    [Fact]
    public void An_update_with_only_empty_windows_reports_nothing_instead_of_zero_percent()
    {
        var update = JsonSerializer.Deserialize(
            """{"rateLimits":{"limitId":"codex","primary":{"usedPercent":0,"windowDurationMins":300},"secondary":{"usedPercent":0,"windowDurationMins":10080}}}""",
            CodexJsonContext.Default.RateLimitsUpdatedNotification);

        CodexRateLimitsMapper.FromUpdate(update!.RateLimits).Should().BeNull();
    }

    [Fact]
    public void A_read_with_only_empty_windows_is_unsupported_instead_of_zero_percent()
    {
        var result = JsonSerializer.Deserialize(
            """{"rateLimits":{"limitId":"codex","primary":{"usedPercent":0},"secondary":{"usedPercent":0}}}""",
            CodexJsonContext.Default.RateLimitsReadResult);

        CodexRateLimitsMapper.FromResult(result).Windows.Should().BeEmpty();
    }

    [Theory]
    [InlineData("chatgpt authentication required", UsageLimitState.ApiKey)]
    [InlineData("authentication required", UsageLimitState.SignedOut)]
    [InlineData("429 Too Many Requests", UsageLimitState.RateLimited)]
    [InlineData("boom", UsageLimitState.Unavailable)]
    public void Errors_map_to_states(string message, UsageLimitState expected) =>
        CodexRateLimitsMapper.FromError(message).State.Should().Be(expected);

    [Fact]
    public void Empty_result_is_unsupported() =>
        CodexRateLimitsMapper.FromResult(new Laneforge.Agents.Codex.Protocol.Responses.RateLimitsReadResult()).State.Should().Be(UsageLimitState.Unsupported);
}
