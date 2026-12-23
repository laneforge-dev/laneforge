using System.Text;
using Laneforge.Agents.Models.Hooks;
using Laneforge.Agents.Models.Identity;
using Laneforge.Cli.Commands.Mcp;
using Laneforge.Cli.IntegrationTests.Support;
using Laneforge.Cli.Live;
using Laneforge.Testing.Hosting;

namespace Laneforge.Cli.IntegrationTests.Mcp;

public sealed class McpServerTests : IDisposable
{
    private const string Shared =
        """{"content":[{"type":"text","text":"Shared the file with the user."}],"structuredContent":{"mediaId":"6f1c1f0e-5d4b-4a43-9a52-0d7f5bbd3a11"},"isError":false}""";

    private static readonly McpContext Claude =
        new(new AgentId("claude-code"), "/work/repo", "env-session", "1.2.3");

    private static readonly McpContext Codex = new(new AgentId("codex"), "/plugin", null, "1.2.3");

    private readonly McpHost _host = new(Path.Combine(Path.GetTempPath(), "laneforge-tests", Guid.NewGuid().ToString("N")));

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public void Dispose() => _host.Dispose();

    [Theory]
    [InlineData("2025-06-18", "2025-06-18")]
    [InlineData("2024-11-05", "2024-11-05")]
    [InlineData("2099-01-01", "2025-11-25")]
    public async Task Initialize_Should_NegotiateProtocolVersion(string requested, string expected)
    {
        using var response = await SendAsync(
            Claude,
            $$$$"""{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"{{{{requested}}}}","capabilities":{},"clientInfo":{"name":"t","version":"1"}}}""");
        var result = response!.RootElement.GetProperty("result");

        response.RootElement.GetProperty("id").GetInt32().Should().Be(1);
        result.GetProperty("protocolVersion").GetString().Should().Be(expected);
        result.GetProperty("capabilities").GetProperty("tools").ValueKind.Should().Be(JsonValueKind.Object);
        result.GetProperty("serverInfo").GetProperty("name").GetString().Should().Be("laneforge");
        result.GetProperty("serverInfo").GetProperty("version").GetString().Should().Be("1.2.3");
    }

    [Fact]
    public async Task Notifications_Should_GetNoResponse()
    {
        var server = Server(new RecordingLiveApp());

        var response = await server.HandleAsync(Claude, """{"jsonrpc":"2.0","method":"notifications/initialized"}""", Token);

        response.Should().BeNull();
    }

    [Fact]
    public async Task UnknownMethods_Should_ReturnMethodNotFound_So_ClientsFallBackToInitialize()
    {
        using var response = await SendAsync(Claude, """{"jsonrpc":"2.0","id":"d","method":"server/discover","params":{}}""");

        response!.RootElement.GetProperty("id").GetString().Should().Be("d");
        response.RootElement.GetProperty("error").GetProperty("code").GetInt32().Should().Be(-32601);
    }

    [Fact]
    public async Task InvalidJson_Should_ReturnParseError()
    {
        using var response = await SendAsync(Claude, "{not json");

        response!.RootElement.GetProperty("id").ValueKind.Should().Be(JsonValueKind.Null);
        response.RootElement.GetProperty("error").GetProperty("code").GetInt32().Should().Be(-32700);
    }

    [Fact]
    public async Task ToolsList_Should_DescribeShareFile()
    {
        using var response = await SendAsync(Codex, """{"jsonrpc":"2.0","id":2,"method":"tools/list"}""");
        var tool = response!.RootElement.GetProperty("result").GetProperty("tools").EnumerateArray()
            .Should().ContainSingle(candidate => candidate.GetProperty("name").GetString() == "share_file").Subject;
        var annotations = tool.GetProperty("annotations");

        tool.GetProperty("name").GetString().Should().Be("share_file");
        tool.GetProperty("inputSchema").GetProperty("required").EnumerateArray().Select(value => value.GetString())
            .Should().Equal("path");
        tool.GetProperty("inputSchema").GetProperty("properties").TryGetProperty("caption", out _).Should().BeTrue();
        annotations.GetProperty("readOnlyHint").GetBoolean().Should().BeTrue();
        annotations.GetProperty("destructiveHint").GetBoolean().Should().BeFalse();
        annotations.GetProperty("openWorldHint").GetBoolean().Should().BeFalse();
        tool.GetProperty("_meta").GetProperty("anthropic/alwaysLoad").GetBoolean().Should().BeTrue();
    }

    [Fact]
    public async Task ShareFile_Should_ForwardEveryClaudeIdentifier()
    {
        var client = new RecordingLiveApp().Answers(Shared);

        using var response = await SendAsync(
            Claude,
            """{"jsonrpc":"2.0","id":3,"method":"tools/call","params":{"name":"share_file","arguments":{"path":"out/report.pdf","caption":"Q3"},"_meta":{"claudecode/toolUseId":"toolu_9"}}}""",
            client);
        var result = response!.RootElement.GetProperty("result");

        var call = client.Hooks.Should().ContainSingle().Subject;
        call.Agent.Should().Be("claude-code");
        call.Kind.Should().Be(AgentHookKind.ShareFile);
        AssertPayload(call, "env-session", "/work/repo", "out/report.pdf", "Q3", "toolu_9");
        result.GetProperty("isError").GetBoolean().Should().BeFalse();
        result.GetProperty("content")[0].GetProperty("text").GetString().Should().Be("Shared the file with the user.");
        result.GetProperty("structuredContent").GetProperty("mediaId").GetString().Should().StartWith("6f1c1f0e");
    }

    [Theory]
    [InlineData("""{"threadId":"thread-1","sessionId":"other"}""")]
    [InlineData("""{"x-codex-turn-metadata":{"session_id":"s","thread_id":"thread-1","turn_id":"t"}}""")]
    public async Task ShareFile_Should_ForwardCodexThread(string meta)
    {
        var client = new RecordingLiveApp().Answers(Shared);

        using var response = await SendAsync(
            Codex,
            $$$$"""{"jsonrpc":"2.0","id":4,"method":"tools/call","params":{"name":"share_file","arguments":{"path":"/tmp/a.png"},"_meta":{{{{meta}}}}}}""",
            client);

        AssertPayload(client.Hooks.Should().ContainSingle().Subject, "thread-1", "/plugin", "/tmp/a.png", null, null);
    }

    [Fact]
    public async Task ShareFile_Should_ReturnToolError_When_PathIsMissing()
    {
        var client = new RecordingLiveApp().Answers(Shared);

        using var response = await SendAsync(
            Claude,
            """{"jsonrpc":"2.0","id":5,"method":"tools/call","params":{"name":"share_file","arguments":{}}}""",
            client);
        var result = response!.RootElement.GetProperty("result");

        client.Hooks.Should().BeEmpty();
        result.GetProperty("isError").GetBoolean().Should().BeTrue();
        result.GetProperty("content")[0].GetProperty("text").GetString().Should().Be("path is required.");
    }

    [Fact]
    public async Task ShareFile_Should_ReturnHostMessage_When_HostRejects()
    {
        var client = new RecordingLiveApp().Throws(LiveRequestFailedException.From(404, LaneforgeErrorKind.NotFound, """{"detail":"No file exists at '/x'."}"""u8.ToArray()));

        using var response = await SendAsync(Claude, ShareCall("/x"), client);
        var result = response!.RootElement.GetProperty("result");

        result.GetProperty("isError").GetBoolean().Should().BeTrue();
        result.GetProperty("content")[0].GetProperty("text").GetString().Should().Be("No file exists at '/x'.");
    }

    [Fact]
    public async Task ShareFile_Should_ExplainHowToStartLaneforge_When_HostIsNotRunning()
    {
        var client = new RecordingLiveApp().Throws(new LiveHostNotRunningException());

        using var response = await SendAsync(Claude, ShareCall("/x"), client);

        response!.RootElement.GetProperty("result").GetProperty("content")[0].GetProperty("text").GetString()
            .Should().Be("Laneforge is not running. Start the Laneforge app, then call share_file again.");
    }

    [Fact]
    public async Task UnknownTool_Should_ReturnInvalidParams()
    {
        using var response = await SendAsync(
            Claude,
            """{"jsonrpc":"2.0","id":6,"method":"tools/call","params":{"name":"delete_everything","arguments":{}}}""");

        response!.RootElement.GetProperty("error").GetProperty("code").GetInt32().Should().Be(-32602);
    }

    [Fact]
    public async Task RunAsync_Should_AnswerEachRequestOnItsOwnLine()
    {
        var server = Server(new RecordingLiveApp());
        using var input = new MemoryStream(Encoding.UTF8.GetBytes(
            """
            {"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-06-18"}}
            {"jsonrpc":"2.0","method":"notifications/initialized"}

            {"jsonrpc":"2.0","id":2,"method":"ping"}
            """));
        using var output = new MemoryStream();

        await server.RunAsync(Claude, input, output, Token);
        var lines = Encoding.UTF8.GetString(output.ToArray()).Split('\n', StringSplitOptions.RemoveEmptyEntries);

        lines.Should().HaveCount(2);
        lines[1].Should().Be("""{"jsonrpc":"2.0","id":2,"result":{}}""");
    }

    [Fact]
    public async Task ShareFile_Should_ReturnToolError_When_SessionIsUnknown()
    {
        using var response = await SendAsync(Claude, ShareCall("/x"), new RecordingLiveApp());

        response!.RootElement.GetProperty("result").GetProperty("isError").GetBoolean().Should().BeTrue();
    }

    [Fact]
    public async Task McpCommand_Should_ReportHostNotRunning_When_DiscoveryFileIsMissing()
    {
        using var cli = new CliHarness();

        var result = await cli.RunWithInputAsync(ShareCall("/x") + "\n", "mcp", "codex");

        result.ExitCode.Should().Be(0, result.Error);
        using var response = JsonDocument.Parse(result.Output);
        response.RootElement.GetProperty("result").GetProperty("isError").GetBoolean().Should().BeTrue();
    }

    private static string ShareCall(string path) =>
        $$$$"""{"jsonrpc":"2.0","id":7,"method":"tools/call","params":{"name":"share_file","arguments":{"path":"{{{{path}}}}"}}}""";

    private McpServer Server(RecordingLiveApp live) => _host.With(live);

    private static void AssertPayload(HookCall call, string? session, string? cwd, string path, string? caption, string? toolUseId)
    {
        using var payload = JsonDocument.Parse(call.Payload);
        Text("session_id").Should().Be(session);
        Text("cwd").Should().Be(cwd);
        Text("path").Should().Be(path);
        Text("caption").Should().Be(caption);
        Text("tool_use_id").Should().Be(toolUseId);

        string? Text(string name) => payload.RootElement.TryGetProperty(name, out var value) ? value.GetString() : null;
    }

    private async Task<JsonDocument?> SendAsync(McpContext context, string line, RecordingLiveApp? client = null)
    {
        var response = await Server(client ?? new RecordingLiveApp().Answers(Shared)).HandleAsync(context, line, Token);
        return response is null ? null : JsonDocument.Parse(response);
    }
}
