using System.Text.Json;
using Laneforge.Core.Agents.Json;
using Microsoft.Extensions.Options;

namespace Laneforge.Core.UnitTests.Tests.Agents;

public sealed class CodexAccountTests
{
    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(30);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("""{"id":2,"result":{"account":{"type":"chatgpt","email":"a@b.c","planType":"plus"},"requiresOpenaiAuth":true}}""", "LoggedIn")]
    [InlineData("""{"id":2,"result":{"account":{"type":"apiKey"},"requiresOpenaiAuth":true}}""", "LoggedIn")]
    [InlineData("""{"id":2,"result":{"account":null,"requiresOpenaiAuth":false}}""", "LoggedIn")]
    [InlineData("""{"id":2,"result":{"account":null,"requiresOpenaiAuth":true}}""", "NotLoggedIn")]
    [InlineData("""{"id":2,"result":{}}""", "Unknown")]
    [InlineData("""{"id":2,"error":{"code":-32601,"message":"unknown method"}}""", "Unknown")]
    public void Parse_Should_MapAccountReadResponse_When_ResponseIsGiven(string json, string expected)
    {
        var response = JsonLine.TryRead(json, CodexJsonContext.Default.JsonRpcMessage);

        CodexAccountParser.Parse(response).ToString().Should().Be(expected);
    }

    [Fact]
    public void AccountReadParams_Should_NotRefreshToken_When_Written()
    {
        var line = CodexMessages.AccountRead(2);

        using var document = JsonDocument.Parse(line);
        document.RootElement.GetProperty("method").GetString().Should().Be("account/read");
        document.RootElement.GetProperty("params").GetProperty("refreshToken").GetBoolean().Should().BeFalse();
    }

    [Fact]
    public async Task CheckAsync_Should_ReturnNotLoggedIn_When_CodexRequiresAuth()
    {
        var status = await CreateChecker().CheckAsync(FakeAgentExecutables.Codex, Token);

        status.Should().Be(CodexLoginStatus.NotLoggedIn);
    }

    [Fact]
    public async Task CheckAsync_Should_ReturnUnknown_When_ProcessIsNotAnAppServer()
    {
        var timeProvider = new FakeTimeProvider();

        var status = await timeProvider.AdvanceUntilCompletedAsync(
            CreateChecker(timeProvider).CheckAsync(FakeAgentExecutables.Claude, Token), RequestTimeout, Token);

        status.Should().Be(CodexLoginStatus.Unknown);
    }

    [Fact]
    public async Task CheckAsync_Should_ReturnUnknown_When_PathDoesNotExist()
    {
        var status = await CreateChecker().CheckAsync("/nonexistent/codex", Token);

        status.Should().Be(CodexLoginStatus.Unknown);
    }

    private static CodexAccountChecker CreateChecker(TimeProvider? timeProvider = null) =>
        new(new CodexAppServerProbe(
            Options.Create(new CodexOptions { RequestTimeout = RequestTimeout }),
            TestPlatform.Launcher,
            timeProvider ?? TimeProvider.System));
}
