using System.Text;
using System.Text.Json;
using Laneforge.Cli.Common.Host;
using Laneforge.Cli.Common.Processes;
using Laneforge.Cli.Features.Mcp;
using Laneforge.Contracts.Features.Agents.Models;
using Laneforge.Contracts.Features.Media.Models;
using Laneforge.Contracts.Features.Share.Endpoints.ShareFile;

namespace Laneforge.Cli.IntegrationTests.Features.Mcp;

public sealed class McpServerTests
{
    private static readonly Guid MediaId = Guid.Parse("6f1c1f0e-5d4b-4a43-9a52-0d7f5bbd3a11");

    private static readonly McpContext Claude =
        new(AgentVendorContract.ClaudeCode, "/work/repo", "env-session", 4242, "1.2.3");

    private static readonly McpContext Codex = new(AgentVendorContract.Codex, "/plugin", null, 77, "1.2.3");

    private static CancellationToken Token => TestContext.Current.CancellationToken;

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
        var server = new McpServer(Client());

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
        var tool = response!.RootElement.GetProperty("result").GetProperty("tools").EnumerateArray().Should().ContainSingle().Subject;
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
        var client = Client();

        using var response = await SendAsync(
            Claude,
            """{"jsonrpc":"2.0","id":3,"method":"tools/call","params":{"name":"share_file","arguments":{"path":"out/report.pdf","caption":"Q3"},"_meta":{"claudecode/toolUseId":"toolu_9"}}}""",
            client);
        var result = response!.RootElement.GetProperty("result");

        client.Requests.Should().Equal(new ShareFileRequest(
            AgentVendorContract.ClaudeCode, "out/report.pdf", "Q3", "/work/repo", "toolu_9", null, "env-session", 4242));
        result.GetProperty("isError").GetBoolean().Should().BeFalse();
        result.GetProperty("content")[0].GetProperty("text").GetString().Should().Be("Shared report.pdf with the user.");
        result.GetProperty("structuredContent").GetProperty("mediaId").GetGuid().Should().Be(MediaId);
    }

    [Theory]
    [InlineData("""{"threadId":"thread-1","sessionId":"other"}""")]
    [InlineData("""{"x-codex-turn-metadata":{"session_id":"s","thread_id":"thread-1","turn_id":"t"}}""")]
    public async Task ShareFile_Should_ForwardCodexThread(string meta)
    {
        var client = Client();

        using var response = await SendAsync(
            Codex,
            $$$$"""{"jsonrpc":"2.0","id":4,"method":"tools/call","params":{"name":"share_file","arguments":{"path":"/tmp/a.png"},"_meta":{{{{meta}}}}}}""",
            client);

        client.Requests.Should().ContainSingle().Which.Should().Be(new ShareFileRequest(
            AgentVendorContract.Codex, "/tmp/a.png", null, "/plugin", null, "thread-1", null, 77));
    }

    [Fact]
    public async Task ShareFile_Should_ReturnToolError_When_PathIsMissing()
    {
        var client = Client();

        using var response = await SendAsync(
            Claude,
            """{"jsonrpc":"2.0","id":5,"method":"tools/call","params":{"name":"share_file","arguments":{}}}""",
            client);
        var result = response!.RootElement.GetProperty("result");

        client.Requests.Should().BeEmpty();
        result.GetProperty("isError").GetBoolean().Should().BeTrue();
        result.GetProperty("content")[0].GetProperty("text").GetString().Should().Be("path is required.");
    }

    [Fact]
    public async Task ShareFile_Should_ReturnHostMessage_When_HostRejects()
    {
        var client = new RecordingShareFileClient(_ => throw new HostRequestFailedException("No file exists at '/x'."));

        using var response = await SendAsync(Claude, ShareCall("/x"), client);
        var result = response!.RootElement.GetProperty("result");

        result.GetProperty("isError").GetBoolean().Should().BeTrue();
        result.GetProperty("content")[0].GetProperty("text").GetString().Should().Be("No file exists at '/x'.");
    }

    [Fact]
    public async Task ShareFile_Should_ExplainHowToStartLaneforge_When_HostIsNotRunning()
    {
        var client = new RecordingShareFileClient(_ => throw new HostNotRunningException());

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
        var server = new McpServer(Client());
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
    public void ParentProcess_Should_ReturnAnotherProcess()
    {
        ParentProcess.TryGetId().Should().BeGreaterThan(0).And.NotBe(Environment.ProcessId);
    }

    [Fact]
    public async Task McpCommand_Should_ReportHostNotRunning_When_DiscoveryFileIsMissing()
    {
        var directory = Path.Combine(Path.GetTempPath(), "laneforge-tests", Guid.NewGuid().ToString("N"));

        var result = await CliTest.RunWithInputAsync(
            ["mcp", "codex"],
            ShareCall("/x") + "\n",
            new Dictionary<string, string?> { ["LANEFORGE_HOOK_FILE"] = Path.Combine(directory, "hook.json") });

        result.ExitCode.Should().Be(0, result.Error);
        using var response = JsonDocument.Parse(result.Output);
        response.RootElement.GetProperty("result").GetProperty("isError").GetBoolean().Should().BeTrue();
    }

    private static string ShareCall(string path) =>
        $$$$"""{"jsonrpc":"2.0","id":7,"method":"tools/call","params":{"name":"share_file","arguments":{"path":"{{{{path}}}}"}}}""";

    private static RecordingShareFileClient Client() =>
        new(request => new ShareFileResponse(MediaId, Path.GetFileName(request.Path), AgentMediaKindContract.File));

    private static async Task<JsonDocument?> SendAsync(McpContext context, string line, RecordingShareFileClient? client = null)
    {
        var response = await new McpServer(client ?? Client()).HandleAsync(context, line, Token);
        return response is null ? null : JsonDocument.Parse(response);
    }
}
