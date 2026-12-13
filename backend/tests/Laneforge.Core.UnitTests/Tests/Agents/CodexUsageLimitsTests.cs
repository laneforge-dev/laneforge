using System.Text.Json;
using Laneforge.Core.Agents.Codex.Protocol.JsonRpc;
using Laneforge.Core.Agents.Json;
using Laneforge.Core.Agents.UsageLimits;
using Microsoft.Extensions.Options;

namespace Laneforge.Core.UnitTests.Tests.Agents;

public sealed class CodexUsageLimitsTests
{
    private const string Fixture = "rate-limits-read-0.174.0.json";

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public void FromReadResponse_Should_MapWindowsPlanCreditsAndReachedLimit_When_FixtureIsRead()
    {
        var reading = CodexRateLimitsMapper.FromReadResponse(Read(LoadFixture()));

        reading.State.Should().Be(UsageLimitState.Available);
        reading.Plan.Should().Be("plus");
        reading.LimitReached.Should().BeTrue();
        reading.Credits.Should().Be(new UsageLimitCredits(false, false, "0"));
        reading.Windows.Should().Equal(
            new UsageLimitWindow("codex:primary", UsageLimitWindowKind.Session, "5-hour window", 0,
                DateTimeOffset.FromUnixTimeSeconds(1796673662), 300),
            new UsageLimitWindow("codex:secondary", UsageLimitWindowKind.Weekly, "Weekly", 100,
                DateTimeOffset.FromUnixTimeSeconds(1796892072), 10080));
    }

    [Fact]
    public void FromReadResponse_Should_AddModelBuckets_When_ExtraLimitIdsAreReported()
    {
        var response = Read("""
            {"id":2,"result":{"rateLimits":{"limitId":"codex","primary":{"usedPercent":10,"windowDurationMins":300,"resetsAt":100}},
            "rateLimitsByLimitId":{"codex":{"limitId":"codex","primary":{"usedPercent":10,"windowDurationMins":300,"resetsAt":100}},
            "codex_other":{"limitName":"GPT-5 Pro","primary":{"usedPercent":120,"windowDurationMins":10080},"secondary":null,"futureField":1}},
            "futureField":{"x":1}}}
            """);

        var reading = CodexRateLimitsMapper.FromReadResponse(response);

        reading.LimitReached.Should().BeFalse();
        reading.Windows.Select(window => (window.Id, window.Kind, window.Label, window.UsedPercent)).Should().Equal(
            ("codex:primary", UsageLimitWindowKind.Session, "5-hour window", 10d),
            ("codex_other:primary", UsageLimitWindowKind.WeeklyModel, "GPT-5 Pro · Weekly", 120d));
    }

    [Fact]
    public void FromReadResponse_Should_NotInferRestoredAccess_When_OrdinaryUsageIsNotAllowed()
    {
        var response = Read("""{"id":2,"result":{"ordinaryUsageAllowed":false,"rateLimits":{"primary":{"usedPercent":5}}}}""");

        CodexRateLimitsMapper.FromReadResponse(response).LimitReached.Should().BeTrue();
    }

    [Fact]
    public void FromReadResponse_Should_ShowSpendLimit_When_IndividualLimitIsReported()
    {
        var response = Read("""
            {"id":2,"result":{"rateLimits":{"limitId":"codex","individualLimit":{"limit":"50","used":"20","remainingPercent":60,"resetsAt":200,"unit":"usd"}}}}
            """);

        CodexRateLimitsMapper.FromReadResponse(response).Windows.Should().Equal(
            new UsageLimitWindow("codex:spend", UsageLimitWindowKind.Other, "Spend limit", 40, DateTimeOffset.FromUnixTimeSeconds(200), null));
    }

    [Fact]
    public void FromReadResponse_Should_IgnoreSpendLimit_When_LimitIsUnlimited()
    {
        var response = Read("""
            {"id":2,"result":{"rateLimits":{"individualLimit":{"limit":"unlimited","used":"0","remainingPercent":100,"resetsAt":200}}}}
            """);

        CodexRateLimitsMapper.FromReadResponse(response).State.Should().Be(UsageLimitState.Unsupported);
    }

    [Theory]
    [InlineData("""{"id":2,"error":{"code":-32600,"message":"codex account authentication required to read rate limits"}}""", "SignedOut")]
    [InlineData("""{"id":2,"error":{"code":-32600,"message":"chatgpt authentication required to read rate limits"}}""", "ApiKey")]
    [InlineData("""{"id":2,"error":{"code":-32603,"message":"failed to fetch codex rate limits: 429 Too Many Requests"}}""", "RateLimited")]
    [InlineData("""{"id":2,"error":{"code":-32603,"message":"failed to fetch codex rate limits: timeout"}}""", "Unavailable")]
    [InlineData("""{"id":2,"error":{"code":-32601,"message":"unknown method"}}""", "Unavailable")]
    [InlineData("""{"id":2,"result":"not an object"}""", "Unavailable")]
    [InlineData("""{"id":2,"result":{"rateLimits":{}}}""", "Unsupported")]
    public void FromReadResponse_Should_MapState_When_ResponseIsGiven(string json, string expected)
    {
        CodexRateLimitsMapper.FromReadResponse(Read(json)).State.ToString().Should().Be(expected);
    }

    [Fact]
    public void FromReadResponse_Should_ReturnUnavailable_When_ResponseIsMissing()
    {
        CodexRateLimitsMapper.FromReadResponse(null).State.Should().Be(UsageLimitState.Unavailable);
    }

    [Fact]
    public void RateLimitsRead_Should_ExcludeResetCreditDetails_When_Written()
    {
        using var document = JsonDocument.Parse(CodexMessages.RateLimitsRead(2));

        document.RootElement.GetProperty("method").GetString().Should().Be("account/rateLimits/read");
        document.RootElement.GetProperty("params").GetProperty("excludeResetCreditDetails").GetBoolean().Should().BeTrue();
    }

    [Fact]
    public void Parse_Should_EmitPartialReading_When_RateLimitsUpdatedNotificationArrives()
    {
        using var document = JsonDocument.Parse("""
            {"rateLimits":{"limitId":"codex","primary":{"usedPercent":42,"windowDurationMins":300,"resetsAt":100},"secondary":null,"planType":null}}
            """);

        var events = new CodexEventParser().Parse("account/rateLimits/updated", document.RootElement);

        var reading = events.Should().ContainSingle().Which.UsageLimits!;
        events[0].Kind.Should().Be(AgentEventKind.UsageLimits);
        reading.Plan.Should().BeNull();
        reading.Credits.Should().BeNull();
        reading.Windows.Should().Equal(
            new UsageLimitWindow("codex:primary", UsageLimitWindowKind.Session, "5-hour window", 42, DateTimeOffset.FromUnixTimeSeconds(100), 300));
    }

    [Fact]
    public void MergeUpdate_Should_KeepUnchangedValues_When_UpdateIsSparse()
    {
        var full = CodexRateLimitsMapper.FromReadResponse(Read(LoadFixture()));
        var update = CodexRateLimitsMapper.FromUpdate(new() { Primary = new() { UsedPercent = 42, WindowDurationMins = 300 } })!;

        var merged = full.MergeUpdate(update);

        merged.Plan.Should().Be("plus");
        merged.Credits.Should().Be(full.Credits);
        merged.LimitReached.Should().BeTrue();
        merged.Windows.Select(window => (window.Id, window.UsedPercent)).Should().BeEquivalentTo(
            [("codex:secondary", 100d), ("codex:primary", 42d)]);
    }

    [Fact]
    public async Task ReadAsync_Should_ReadFixture_When_CodexIsSignedInWithChatGpt()
    {
        var reading = await CreateReader().ReadAsync(FakeAgentExecutables.CodexLoggedIn, Token);

        reading.State.Should().Be(UsageLimitState.Available);
        reading.Windows.Should().HaveCount(2);
    }

    [Fact]
    public async Task ReadAsync_Should_ReturnSignedOut_When_CodexRequiresAuth()
    {
        var reading = await CreateReader().ReadAsync(FakeAgentExecutables.Codex, Token);

        reading.State.Should().Be(UsageLimitState.SignedOut);
    }

    [Fact]
    public async Task ReadAsync_Should_ReturnUnavailable_When_PathDoesNotExist()
    {
        var reading = await CreateReader().ReadAsync("/nonexistent/codex", Token);

        reading.State.Should().Be(UsageLimitState.Unavailable);
    }

    private static string LoadFixture() =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Codex", Fixture));

    private static JsonRpcMessage? Read(string json) =>
        JsonLine.TryRead(json.ReplaceLineEndings(string.Empty), CodexJsonContext.Default.JsonRpcMessage);

    private static CodexUsageLimitsReader CreateReader() =>
        new(new CodexAppServerProbe(
            Options.Create(new CodexOptions { RequestTimeout = TimeSpan.FromSeconds(30) }),
            TestPlatform.Launcher,
            TimeProvider.System));
}
