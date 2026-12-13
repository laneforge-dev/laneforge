using Laneforge.Core.Abstraction.Agents;
using Laneforge.Core.Agents.UsageLimits;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Laneforge.Core.UnitTests.Tests.Agents;

public sealed class ClaudeUsageLimitsTests
{
    private const string Fixture = "usage-2.1.337.jsonl";

    private const string ZeroResult =
        """{"type":"result","subtype":"success","is_error":false,"result":"","total_cost_usd":0,"usage":{"input_tokens":0,"output_tokens":0},"modelUsage":{}}""";

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public void Parse_Should_MapUsageReport_When_FixtureIsRead()
    {
        var result = ClaudeUsageParser.Parse(LoadFixture());

        result.ConsumedModelUsage.Should().BeFalse();
        result.Reading.State.Should().Be(UsageLimitState.Available);
        result.Reading.LimitReached.Should().BeFalse();
        result.Reading.Windows.Should().Equal(
            new UsageLimitWindow("claude:session", UsageLimitWindowKind.Session, "5-hour window", 36,
                DateTimeOffset.Parse("2026-12-07T18:30:00.337184+01:00", System.Globalization.CultureInfo.InvariantCulture), 300),
            new UsageLimitWindow("claude:weekly", UsageLimitWindowKind.Weekly, "Weekly", 40,
                DateTimeOffset.Parse("2026-12-10T23:00:00.337213+01:00", System.Globalization.CultureInfo.InvariantCulture), 10080),
            new UsageLimitWindow("claude:weekly:Fable", UsageLimitWindowKind.WeeklyModel, "Weekly · Fable", 0,
                DateTimeOffset.Parse("2026-12-10T23:00:00+01:00", System.Globalization.CultureInfo.InvariantCulture), 10080));
    }

    [Fact]
    public void Parse_Should_FallBackToText_When_UsageReportIsMissing()
    {
        var lines = LoadFixture().Where(line => !line.Contains("\"usage_report\"", StringComparison.Ordinal));

        var reading = ClaudeUsageParser.Parse(lines).Reading;

        reading.State.Should().Be(UsageLimitState.Available);
        reading.Windows.Select(window => (window.Id, window.UsedPercent, window.ResetsAt)).Should().Equal(
            ("claude:session", 36d, (DateTimeOffset?)null),
            ("claude:weekly", 40d, null),
            ("claude:weekly:Fable", 0d, null));
    }

    [Fact]
    public void Parse_Should_SkipUnknownFieldsAndMapUnknownKinds_When_ReportDrifts()
    {
        var reading = ClaudeUsageParser.Parse(
        [
            """{"type":"assistant","message":{"model":"<synthetic>","content":[]},"usage_report":{"rate_limits":{"limits":[{"kind":"monthly_all","group":"monthly","percent":120,"resets_at":"not a date","future":true},{"kind":"session","percent":null}],"extra_usage":{"is_enabled":true,"utilization":15}},"future":{}}}""",
            ZeroResult
        ]).Reading;

        reading.LimitReached.Should().BeTrue();
        reading.Windows.Should().Equal(
            new UsageLimitWindow("claude:monthly_all", UsageLimitWindowKind.Other, "monthly", 120, null, null),
            new UsageLimitWindow("claude:extra", UsageLimitWindowKind.Other, "Extra usage", 15, null, null));
    }

    [Fact]
    public void Parse_Should_FlagConsumedModelUsage_When_ResultReportsTokens()
    {
        var result = ClaudeUsageParser.Parse(LoadFixture().Where(line => !line.Contains("\"result\"", StringComparison.Ordinal)).Append(
            """{"type":"result","is_error":false,"result":"","total_cost_usd":0,"usage":{"input_tokens":44000,"output_tokens":0}}"""));

        result.ConsumedModelUsage.Should().BeTrue();
        result.Reading.State.Should().Be(UsageLimitState.Unavailable);
        result.Reading.Windows.Should().BeEmpty();
    }

    [Theory]
    [InlineData("""{"type":"result","total_cost_usd":0.01}""")]
    [InlineData("""{"type":"result","modelUsage":{"claude-haiku-5-5":{"inputTokens":1}}}""")]
    [InlineData("""{"type":"result","usage":{"cache_read_input_tokens":10}}""")]
    public void Parse_Should_FlagConsumedModelUsage_When_ResultReportsAnyCost(string resultLine)
    {
        ClaudeUsageParser.Parse([resultLine]).ConsumedModelUsage.Should().BeTrue();
    }

    [Theory]
    [InlineData("""{"type":"system","subtype":"init","apiKeySource":"ANTHROPIC_API_KEY"}""", ZeroResult, "ApiKey")]
    [InlineData("""{"type":"system","subtype":"init","apiKeySource":"none"}""", """{"type":"result","is_error":true,"result":"Not logged in · Please run /login"}""", "SignedOut")]
    [InlineData("""{"type":"system","subtype":"init","apiKeySource":"none"}""", """{"type":"result","is_error":true,"result":"Network error"}""", "Unavailable")]
    [InlineData("""{"type":"system","subtype":"init","apiKeySource":"none"}""", """{"type":"result","is_error":false,"result":"/usage is only available for subscription plans."}""", "Unsupported")]
    [InlineData("""{"type":"system","subtype":"init","apiKeySource":"none"}""", """{"type":"result","is_error":true,"result":"Usage rate limited, try again later"}""", "RateLimited")]
    [InlineData("""{"type":"system","subtype":"init","apiKeySource":"none"}""", "not json", "Unavailable")]
    public void Parse_Should_MapState_When_NoLimitsAreReported(string init, string result, string expected)
    {
        ClaudeUsageParser.Parse([init, result]).Reading.State.ToString().Should().Be(expected);
    }

    [Fact]
    public void Arguments_Should_RunUsageCommandWithoutSessionOrMcp_When_Read()
    {
        ClaudeUsageLimitsReader.Arguments.Should().Equal(
            "-p", "/usage", "--output-format", "stream-json", "--verbose", "--no-session-persistence",
            "--strict-mcp-config", "--setting-sources", "project,local");
    }

    [Fact]
    public async Task ReadAsync_Should_StartClaudeDirectlyInNeutralFolder_When_Reading()
    {
        var cwdFile = Path.Combine(Path.GetTempPath(), $"laneforge-usage-cwd-{Guid.NewGuid():N}.txt");
        var launcher = new RecordingProcessLauncher(TestPlatform.Launcher, new Dictionary<string, string>
        {
            ["FAKE_CLAUDE_USAGE_CWD_FILE"] = cwdFile
        });

        var reading = await CreateReader(launcher).ReadAsync(FakeAgentExecutables.Claude, Token);
        var cwd = await File.ReadAllTextAsync(cwdFile, Token);
        File.Delete(cwdFile);

        reading.State.Should().Be(UsageLimitState.Available);
        var startInfo = launcher.Started.Should().ContainSingle().Subject;
        startInfo.FileName.Should().Be(FakeAgentExecutables.Claude);
        startInfo.UseShellExecute.Should().BeFalse();
        startInfo.ArgumentList.Should().Equal(ClaudeUsageLimitsReader.Arguments);
        startInfo.Environment.Keys.Where(ClaudeCodeAdapter.IsInheritedClaudeVariable).Should().BeEmpty();
        startInfo.Environment["DISABLE_AUTOUPDATER"].Should().Be("1");
        Path.GetFileName(cwd.TrimEnd('/', '\\')).Should().Be("laneforge-usage");
    }

    [Fact]
    public async Task ReadAsync_Should_StopReadingClaude_When_ModelUsageIsDetected()
    {
        var launcher = new RecordingProcessLauncher(TestPlatform.Launcher, new Dictionary<string, string> { ["FAKE_CLAUDE_USAGE"] = "tokens" });
        var reader = CreateReader(launcher);

        var first = await reader.ReadAsync(FakeAgentExecutables.Claude, Token);
        var second = await reader.ReadAsync(FakeAgentExecutables.Claude, Token);

        first.State.Should().Be(UsageLimitState.Unavailable);
        second.Should().Be(first);
        reader.IsDisabled.Should().BeTrue();
        launcher.Started.Should().ContainSingle();
    }

    [Fact]
    public async Task ReadAsync_Should_ReturnSignedOut_When_ClaudeIsNotLoggedIn()
    {
        var launcher = new RecordingProcessLauncher(TestPlatform.Launcher, new Dictionary<string, string> { ["FAKE_CLAUDE_USAGE"] = "signed-out" });

        (await CreateReader(launcher).ReadAsync(FakeAgentExecutables.Claude, Token)).State.Should().Be(UsageLimitState.SignedOut);
    }

    [Fact]
    public async Task ReadAsync_Should_ReturnUnavailable_When_PathDoesNotExist()
    {
        var reading = await CreateReader(TestPlatform.Launcher).ReadAsync("/nonexistent/claude", Token);

        reading.State.Should().Be(UsageLimitState.Unavailable);
    }

    private static IEnumerable<string> LoadFixture() =>
        File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "Fixtures", "ClaudeCode", Fixture));

    private static ClaudeUsageLimitsReader CreateReader(IAgentProcessLauncher launcher) =>
        new(launcher, Options.Create(new ClaudeCodeOptions()), TimeProvider.System, NullLogger<ClaudeUsageLimitsReader>.Instance);
}
