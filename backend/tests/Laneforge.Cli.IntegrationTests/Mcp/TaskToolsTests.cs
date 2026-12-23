using System.Net;
using Laneforge.Agents.Models.Identity;
using Laneforge.Cli.Commands.Mcp;
using Laneforge.Cli.IntegrationTests.Support;

namespace Laneforge.Cli.IntegrationTests.Mcp;

public sealed class TaskToolsTests : IDisposable
{
    private const string TaskJson =
        """{"id":"0193a7c2-0000-7000-8000-000000000001","repositoryId":"r1","number":12,"key":"API-12","title":"Add login","description":"Intro\n- [x] schema\n- [ ] endpoint\n  * [ ] nested ui\n- [y] not an item","status":"in-progress","priority":"high","rank":"a0","revision":4,"labels":[{"id":"l1","name":"backend","color":"#123456"}],"laneIds":["lane-1"],"checklist":{"done":1,"total":3},"needsYou":false,"issue":{"number":7,"url":"https://github.com/o/r/issues/7"},"attachments":[{"id":"att-1","name":"shot.png"}]}""";

    private static readonly McpContext Claude = new(new AgentId("claude-code"), "/work/repo lane", "env-session", "1.2.3");

    private static readonly McpContext Codex = new(new AgentId("codex"), "/plugin", null, "1.2.3");

    private readonly McpHost _host = new(Path.Combine(Path.GetTempPath(), "laneforge-tests", Guid.NewGuid().ToString("N")));
    private readonly StubLiveHost _live;

    public TaskToolsTests() => _live = new StubLiveHost(_host.DiscoveryFile);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public void Dispose()
    {
        _live.Dispose();
        _host.Dispose();
    }

    [Fact]
    public async Task ToolsList_Should_DescribeEveryTaskTool()
    {
        using var response = await SendAsync(Claude, """{"jsonrpc":"2.0","id":1,"method":"tools/list"}""");
        var tools = response.RootElement.GetProperty("result").GetProperty("tools").EnumerateArray()
            .ToDictionary(tool => tool.GetProperty("name").GetString()!);

        tools.Keys.Should().BeEquivalentTo("share_file", "task_read", "task_check_item", "task_update", "task_create", "task_attach");
        Required(tools["task_check_item"]).Should().Equal("index", "checked");
        Required(tools["task_update"]).Should().Equal("revision");
        Required(tools["task_create"]).Should().Equal("title", "description");
        Required(tools["task_attach"]).Should().Equal("path");
        tools["task_read"].GetProperty("annotations").GetProperty("readOnlyHint").GetBoolean().Should().BeTrue();
        tools["task_update"].GetProperty("annotations").GetProperty("destructiveHint").GetBoolean().Should().BeTrue();
        tools["task_create"].GetProperty("inputSchema").GetProperty("properties").GetProperty("priority").GetProperty("enum")
            .EnumerateArray().Select(value => value.GetString()).Should().Equal("none", "urgent", "high", "medium", "low");
    }

    [Fact]
    public async Task Initialize_Should_AnnounceTaskTools()
    {
        using var response = await SendAsync(Claude, """{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-06-18"}}""");

        response.RootElement.GetProperty("result").GetProperty("instructions").GetString()
            .Should().Contain("share_file").And.Contain("task_read").And.Contain("task_check_item");
    }

    [Fact]
    public async Task TaskRead_Should_GetTheLaneTask_WithCallerIdentity_And_ListChecklistIndexes()
    {
        _live.Respond(HttpStatusCode.OK, TaskJson);

        var result = await CallAsync(Claude, "task_read", "{}");

        var request = _live.Requests.Should().ContainSingle().Subject;
        request.Method.Should().Be("GET");
        request.Path.Should().Be("/api/agent/task");
        request.Query.Should().Be("?agentId=claude-code&sessionId=env-session&cwd=%2Fwork%2Frepo%20lane");
        result.GetProperty("isError").GetBoolean().Should().BeFalse();
        var text = Text(result);
        text.Should().StartWith("API-12 Add login\n");
        text.Should().Contain("Status: in-progress | Priority: high | Revision: 4");
        text.Should().Contain("Labels: backend");
        text.Should().Contain("GitHub issue: #7 https://github.com/o/r/issues/7");
        text.Should().Contain("Checklist (1/3 done, use the index with task_check_item):\n0. [x] schema\n1. [ ] endpoint\n2. [ ] nested ui\n");
        text.Should().NotContain("3. [");
        text.Should().Contain("- shot.png (attachment:att-1)");
        result.GetProperty("structuredContent").GetProperty("revision").GetInt32().Should().Be(4);
    }

    [Fact]
    public async Task TaskRead_Should_UseTheCodexThread()
    {
        _live.Respond(HttpStatusCode.OK, TaskJson);

        await CallAsync(Codex, "task_read", "{}", """{"threadId":"thread-1"}""");

        _live.Requests.Should().ContainSingle().Which.Query.Should().Be("?agentId=codex&sessionId=thread-1&cwd=%2Fplugin");
    }

    [Fact]
    public async Task TaskRead_Should_ReturnHostDetail_When_LaneHasNoTask()
    {
        _live.Respond(HttpStatusCode.NotFound, """{"title":"Not found","detail":"This lane has no task.","errorCode":"Task.NotFound"}""");

        var result = await CallAsync(Claude, "task_read", "{}");

        result.GetProperty("isError").GetBoolean().Should().BeTrue();
        Text(result).Should().Be("This lane has no task.");
    }

    [Fact]
    public async Task TaskCheckItem_Should_PostIndexAndState()
    {
        _live.Respond(HttpStatusCode.OK, TaskJson);

        var result = await CallAsync(Claude, "task_check_item", """{"index":1,"checked":true}""");

        var request = _live.Requests.Should().ContainSingle().Subject;
        request.Method.Should().Be("POST");
        request.Path.Should().Be("/api/agent/task/check-item");
        request.Body.Should().Be("""{"index":1,"checked":true}""");
        Text(result).Should().StartWith("Ticked item 1.");
    }

    [Theory]
    [InlineData("""{"checked":true}""", "index must be a checklist index of 0 or more.")]
    [InlineData("""{"index":-1,"checked":true}""", "index must be a checklist index of 0 or more.")]
    [InlineData("""{"index":0}""", "checked must be true or false.")]
    public async Task TaskCheckItem_Should_RejectInvalidArguments(string arguments, string message)
    {
        var result = await CallAsync(Claude, "task_check_item", arguments);

        _live.Requests.Should().BeEmpty();
        result.GetProperty("isError").GetBoolean().Should().BeTrue();
        Text(result).Should().Be(message);
    }

    [Fact]
    public async Task TaskUpdate_Should_PatchTextWithRevision()
    {
        _live.Respond(HttpStatusCode.OK, TaskJson);

        var result = await CallAsync(Claude, "task_update", """{"description":"New","revision":4}""");

        var request = _live.Requests.Should().ContainSingle().Subject;
        request.Method.Should().Be("PATCH");
        request.Path.Should().Be("/api/agent/task");
        request.Body.Should().Be("""{"revision":4,"description":"New"}""");
        result.GetProperty("isError").GetBoolean().Should().BeFalse();
        Text(result).Should().StartWith("Updated the task.");
    }

    [Theory]
    [InlineData("""{"current":{{TASK}}}""")]
    [InlineData("""{"extensions":{"current":{{TASK}}}}""")]
    public async Task TaskUpdate_Should_ReturnCurrentVersion_On_RevisionConflict(string problem)
    {
        var current = TaskJson.Replace("\"revision\":4", "\"revision\":5", StringComparison.Ordinal);
        _live.Respond(HttpStatusCode.Conflict, problem.Replace("{{TASK}}", current, StringComparison.Ordinal));

        var result = await CallAsync(Claude, "task_update", """{"title":"Mine","revision":4}""");

        result.GetProperty("isError").GetBoolean().Should().BeTrue();
        Text(result).Should().StartWith("The task changed since your revision").And.Contain("revision 5").And.Contain("Revision: 5");
        result.GetProperty("structuredContent").GetProperty("revision").GetInt32().Should().Be(5);
    }

    [Theory]
    [InlineData("""{"title":"x"}""", "revision is required. Read it with task_read.")]
    [InlineData("""{"revision":1}""", "Pass a title, a description or both.")]
    [InlineData("""{"title":" ","revision":1}""", "title must not be empty.")]
    public async Task TaskUpdate_Should_RejectInvalidArguments(string arguments, string message)
    {
        var result = await CallAsync(Claude, "task_update", arguments);

        _live.Requests.Should().BeEmpty();
        Text(result).Should().Be(message);
    }

    [Fact]
    public async Task TaskCreate_Should_PostToTheLaneRepository()
    {
        _live.Respond(HttpStatusCode.OK, TaskJson.Replace("API-12", "API-13", StringComparison.Ordinal));

        var result = await CallAsync(Claude, "task_create", """{"title":"Follow-up","description":"- [ ] a","priority":"low","labels":["backend","ui"]}""");

        var request = _live.Requests.Should().ContainSingle().Subject;
        request.Method.Should().Be("POST");
        request.Path.Should().Be("/api/agent/tasks");
        request.Body.Should().Be("""{"title":"Follow-up","description":"- [ ] a","priority":"low","labels":["backend","ui"]}""");
        Text(result).Should().StartWith("Created API-13 in the backlog.");
    }

    [Theory]
    [InlineData("""{"description":"d"}""", "title is required.")]
    [InlineData("""{"title":"t"}""", "description is required.")]
    [InlineData("""{"title":"t","description":"d","priority":"blocker"}""", "priority must be one of none, urgent, high, medium, low.")]
    [InlineData("""{"title":"t","description":"d","labels":"bug"}""", "labels must be a list of label names.")]
    public async Task TaskCreate_Should_RejectInvalidArguments(string arguments, string message)
    {
        var result = await CallAsync(Claude, "task_create", arguments);

        _live.Requests.Should().BeEmpty();
        Text(result).Should().Be(message);
    }

    [Fact]
    public async Task TaskAttach_Should_PostPathAndInline()
    {
        _live.Respond(HttpStatusCode.OK, TaskJson);

        var result = await CallAsync(Claude, "task_attach", """{"path":"out/shot.png","inline":true}""");

        var request = _live.Requests.Should().ContainSingle().Subject;
        request.Path.Should().Be("/api/agent/task/attachments");
        request.Body.Should().Be("""{"path":"out/shot.png","inline":true}""");
        Text(result).Should().StartWith("Attached out/shot.png to the task.");
    }

    [Fact]
    public async Task TaskAttach_Should_DefaultInlineToFalse()
    {
        _live.Respond(HttpStatusCode.OK, TaskJson);

        await CallAsync(Claude, "task_attach", """{"path":"a.txt"}""");

        _live.Requests.Should().ContainSingle().Which.Body.Should().Be("""{"path":"a.txt","inline":false}""");
    }

    [Fact]
    public async Task TaskTools_Should_ExplainHowToStartLaneforge_When_HostIsNotRunning()
    {
        _live.Dispose();
        File.Delete(_host.DiscoveryFile);

        var result = await CallAsync(Claude, "task_read", "{}");

        result.GetProperty("isError").GetBoolean().Should().BeTrue();
        Text(result).Should().Be("Laneforge is not running. Start the Laneforge app, then call the task tool again.");
    }

    private async Task<JsonElement> CallAsync(McpContext context, string tool, string arguments, string meta = "{}")
    {
        using var response = await SendAsync(
            context,
            $$$"""{"jsonrpc":"2.0","id":9,"method":"tools/call","params":{"name":"{{{tool}}}","arguments":{{{arguments}}},"_meta":{{{meta}}}}}""");
        return response.RootElement.GetProperty("result").Clone();
    }

    private async Task<JsonDocument> SendAsync(McpContext context, string line) =>
        JsonDocument.Parse((await _host.Server.HandleAsync(context, line, Token))!);

    private static string Text(JsonElement result) => result.GetProperty("content")[0].GetProperty("text").GetString()!;

    private static IEnumerable<string?> Required(JsonElement tool) =>
        tool.GetProperty("inputSchema").GetProperty("required").EnumerateArray().Select(value => value.GetString());
}
