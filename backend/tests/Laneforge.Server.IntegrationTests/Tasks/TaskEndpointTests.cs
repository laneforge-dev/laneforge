using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Laneforge.Agents.Models.Identity;
using Laneforge.App.Sessions.Models;
using Laneforge.App.Tasks.Models;
using Laneforge.App.Workspaces.Lanes.Models;
using Laneforge.App.Workspaces.Repositories.Models;
using Laneforge.Contracts.Events;
using Laneforge.Contracts.Json;
using Laneforge.Contracts.Sessions.Models;
using Laneforge.Contracts.Tasks.Models;
using Laneforge.Contracts.Tasks.Requests;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Contracts.Workspaces.Requests;
using Laneforge.Server.IntegrationTests.Support;
using Laneforge.Testing.Agents;
using Laneforge.Testing.Assertions;
using Laneforge.Testing.Async;
using Laneforge.Testing.Hosting;

namespace Laneforge.Server.IntegrationTests.Tasks;

public sealed class TaskEndpointTests : IAsyncLifetime
{
    private const string ExternalSessionId = "ext-task";
    private readonly FakeAgent _agent = FakeAgent.Exclusive();
    private readonly ServerHarness _server;
    private RepositoryRecord _repository = null!;
    private LaneRecord _lane = null!;
    private AgentSessionRecord _session = null!;

    public TaskEndpointTests()
    {
        _server = new ServerHarness(AppHarness.Create().WithFakeAgent(_agent));
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        await _server.InitializeAsync();
        var now = _server.App.Time.GetUtcNow();
        _repository = new RepositoryRecord { Id = Guid.NewGuid(), Path = "/repo", Name = "repo", BaseBranch = "main", RegisteredAt = now };
        var main = new LaneRecord { Id = Guid.NewGuid(), RepositoryId = _repository.Id, Kind = LaneKind.Main, Status = LaneStatus.Ready, Name = "main", Branch = "main", WorktreePath = "/repo", CreatedAt = now };
        _lane = new LaneRecord { Id = Guid.NewGuid(), RepositoryId = _repository.Id, Kind = LaneKind.Branch, Status = LaneStatus.Ready, Name = "feature", Branch = "feature", WorktreePath = "/worktrees/feature", CreatedAt = now };
        _session = new AgentSessionRecord
        {
            Id = Guid.NewGuid(),
            Kind = AgentSessionKindContract.Managed,
            AgentId = _agent.Descriptor.Id,
            RepositoryId = _repository.Id,
            LaneId = _lane.Id,
            ExternalSessionId = ExternalSessionId,
            Cwd = "/worktrees/feature",
            Status = AgentSessionStatusContract.Idle,
            CreatedAt = now,
            UpdatedAt = now
        };
        await _server.CommitAsync(work =>
        {
            work.Store.Repositories.Add(_repository);
            work.Store.Lanes.Add(main);
            work.Store.Lanes.Add(_lane);
            work.Store.AgentSessions.Add(_session);
        });
    }

    public ValueTask DisposeAsync() => _server.DisposeAsync();

    [Fact]
    public async Task Malformed_task_ids_are_not_found()
    {
        using var get = await _server.Ui.Http.GetAsync(TaskRoute(ApiRoutes.Tasks.ById, "doesnotexist"), Token);
        using var attachments = await _server.Ui.Http.GetAsync(TaskRoute(ApiRoutes.Tasks.Attachments, "doesnotexist"), Token);
        using var unlink = await _server.Ui.Http.DeleteAsync(TaskRoute(ApiRoutes.Tasks.LaneById, Guid.NewGuid().ToString()).Replace("{laneId}", "nope", StringComparison.Ordinal), Token);
        using var archived = await _server.Ui.Http.GetAsync(ApiRoutes.Tasks.Archived, Token);

        get.StatusCode.Should().Be(HttpStatusCode.NotFound);
        attachments.StatusCode.Should().Be(HttpStatusCode.NotFound);
        unlink.StatusCode.Should().Be(HttpStatusCode.NotFound);
        archived.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Create_without_a_prefix_is_a_clear_problem()
    {
        using var response = await PostTaskAsync("Task");

        response.Should().BeProblem(LaneforgeErrorKind.Invalid, ErrorCodes.TaskPrefixRequired);
    }

    [Fact]
    public async Task Removing_the_last_prefix_that_tasks_use_is_a_conflict()
    {
        await CreateWithPrefixAsync();

        using var response = await _server.Ui.Http.DeleteAsync(PrefixRoute("API"), Token);

        response.Should().BeProblem(LaneforgeErrorKind.Conflict, ErrorCodes.TaskPrefixInUse);
    }

    [Fact]
    public async Task Prefixes_are_added_made_default_listed_and_removed_with_their_tasks_moved()
    {
        await AddPrefixAsync("web");
        await AddPrefixAsync("ui");
        using var uiTask = await _server.Ui.Http.PostAsJsonAsync(ApiRoutes.Tasks.Collection, new CreateTaskRequest(_repository.Id, "Ui", Prefix: "UI"), ContractsJsonContext.Default.CreateTaskRequest, Token);
        var moved = (await uiTask.Content.ReadFromJsonAsync(ContractsJsonContext.Default.TaskContract, Token))!;
        using var webTask = await PostTaskAsync("Web");
        var web = (await webTask.Content.ReadFromJsonAsync(ContractsJsonContext.Default.TaskContract, Token))!;

        using var defaulted = await _server.Ui.Http.PutAsJsonAsync(Route(ApiRoutes.Repositories.TaskPrefixDefault), new TaskPrefixRequest("UI"), ContractsJsonContext.Default.TaskPrefixRequest, Token);
        using var isDefault = await _server.Ui.Http.DeleteAsync(PrefixRoute("UI"), Token);
        var listed = await _server.Ui.Http.GetFromJsonAsync(Route(ApiRoutes.Repositories.TaskPrefixes), ContractsJsonContext.Default.IReadOnlyListRepositoryTaskPrefixContract, Token);
        using var back = await _server.Ui.Http.PutAsJsonAsync(Route(ApiRoutes.Repositories.TaskPrefixDefault), new TaskPrefixRequest("WEB"), ContractsJsonContext.Default.TaskPrefixRequest, Token);
        using var removed = await _server.Ui.Http.DeleteAsync(PrefixRoute("UI"), Token);
        using var missing = await _server.Ui.Http.DeleteAsync(PrefixRoute("UI"), Token);

        web.Key.Should().Be("WEB-1");
        moved.Key.Should().Be("UI-1");
        (await defaulted.Content.ReadFromJsonAsync(ContractsJsonContext.Default.RepositoryContract, Token))!.TaskPrefix.Should().Be("UI");
        isDefault.Should().BeProblem(LaneforgeErrorKind.Conflict, ErrorCodes.TaskPrefixIsDefault);
        listed.Should().Equal(new RepositoryTaskPrefixContract("WEB", false, 1, 1, 1), new RepositoryTaskPrefixContract("UI", true, 1, 1, 1));
        back.StatusCode.Should().Be(HttpStatusCode.OK);
        (await removed.Content.ReadFromJsonAsync(ContractsJsonContext.Default.RepositoryContract, Token))!.TaskPrefixes.Should().Equal("WEB");
        missing.Should().BeProblem(LaneforgeErrorKind.NotFound, ErrorCodes.TaskPrefixNotFound);
        var task = await _server.Ui.Http.GetFromJsonAsync(TaskRoute(ApiRoutes.Tasks.ById, moved.Id), ContractsJsonContext.Default.TaskContract, Token);
        task!.Key.Should().Be("WEB-2");
    }

    [Fact]
    public async Task An_invalid_prefix_is_a_validation_problem()
    {
        using var response = await _server.Ui.Http.PostAsJsonAsync(Route(ApiRoutes.Repositories.TaskPrefixes), new TaskPrefixRequest("A"), ContractsJsonContext.Default.TaskPrefixRequest, Token);

        response.Should().BeProblem(LaneforgeErrorKind.Invalid, ErrorCodes.ValidationFailed);
    }

    [Fact]
    public async Task Prefix_create_list_and_get_round_trip_with_kebab_wire_values()
    {
        var repository = await AddPrefixAsync("api");
        repository.TaskPrefix.Should().Be("API");
        repository.TaskPrefixes.Should().Equal("API");

        using var created = await _server.Ui.Http.PostAsJsonAsync(
            ApiRoutes.Tasks.Collection,
            new CreateTaskRequest(_repository.Id, "Task", "- [ ] a", TaskStatusContract.InProgress, TaskPriorityContract.Urgent, ["bug"]),
            ContractsJsonContext.Default.CreateTaskRequest,
            Token);
        created.StatusCode.Should().Be(HttpStatusCode.Created);
        var json = await created.Content.ReadAsStringAsync(Token);
        json.Should().Contain("\"status\":\"in-progress\"").And.Contain("\"priority\":\"urgent\"").And.Contain("\"key\":\"API-1\"");
        var task = JsonSerializer.Deserialize(json, ContractsJsonContext.Default.TaskContract)!;

        var list = await _server.Ui.Http.GetFromJsonAsync($"{ApiRoutes.Tasks.Collection}?repositoryId={_repository.Id}", ContractsJsonContext.Default.IReadOnlyListTaskContract, Token);
        var single = await _server.Ui.Http.GetFromJsonAsync(TaskRoute(ApiRoutes.Tasks.ById, task.Id), ContractsJsonContext.Default.TaskContract, Token);

        list.Should().ContainSingle().Which.Id.Should().Be(task.Id);
        single!.Checklist.Should().Be(new TaskChecklistContract(0, 1));
        single.Labels.Should().ContainSingle().Which.Name.Should().Be("bug");
    }

    [Fact]
    public async Task Stale_patch_is_a_conflict_with_the_current_task()
    {
        var task = await CreateWithPrefixAsync();
        using var first = await _server.Ui.Http.PatchAsJsonAsync(TaskRoute(ApiRoutes.Tasks.ById, task.Id), new UpdateTaskRequest(task.Revision, "Renamed"), ContractsJsonContext.Default.UpdateTaskRequest, Token);
        first.StatusCode.Should().Be(HttpStatusCode.OK);

        using var stale = await _server.Ui.Http.PatchAsJsonAsync(TaskRoute(ApiRoutes.Tasks.ById, task.Id), new UpdateTaskRequest(task.Revision, "Lost"), ContractsJsonContext.Default.UpdateTaskRequest, Token);

        stale.Should().BeProblem(LaneforgeErrorKind.Conflict, ErrorCodes.TaskRevisionConflict);
        using var problem = JsonDocument.Parse(await stale.Content.ReadAsStringAsync(Token));
        var current = problem.RootElement.GetProperty("current");
        current.GetProperty("title").GetString().Should().Be("Renamed");
        current.GetProperty("revision").GetInt64().Should().Be(task.Revision + 1);
    }

    [Fact]
    public async Task Move_archive_and_trash_routes_answer()
    {
        var task = await CreateWithPrefixAsync();

        using var moved = await _server.Ui.Http.PostAsJsonAsync(TaskRoute(ApiRoutes.Tasks.Move, task.Id), new MoveTaskRequest(task.Revision, TaskStatusContract.Review), ContractsJsonContext.Default.MoveTaskRequest, Token);
        var movedTask = (await moved.Content.ReadFromJsonAsync(ContractsJsonContext.Default.TaskContract, Token))!;
        using var archived = await _server.Ui.Http.PostAsJsonAsync(TaskRoute(ApiRoutes.Tasks.Archive, task.Id), new TaskRevisionRequest(movedTask.Revision), ContractsJsonContext.Default.TaskRevisionRequest, Token);
        var page = await _server.Ui.Http.GetFromJsonAsync(ApiRoutes.Tasks.Archived, ContractsJsonContext.Default.TaskPageResponse, Token);
        var trash = await _server.Ui.Http.GetFromJsonAsync(ApiRoutes.Tasks.Trash, ContractsJsonContext.Default.TaskPageResponse, Token);

        movedTask.Status.Should().Be(TaskStatusContract.Review);
        archived.StatusCode.Should().Be(HttpStatusCode.OK);
        page!.Items.Should().ContainSingle().Which.Id.Should().Be(task.Id);
        trash!.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task Permanent_delete_and_empty_trash_routes_answer()
    {
        var task = await CreateWithPrefixAsync();
        using var otherCreated = await PostTaskAsync("Other");
        var other = (await otherCreated.Content.ReadFromJsonAsync(ContractsJsonContext.Default.TaskContract, Token))!;
        using var active = await _server.Ui.Http.DeleteAsync(TaskRoute(ApiRoutes.Tasks.ById, task.Id), Token);
        using var trashed = await _server.Ui.Http.PostAsJsonAsync(TaskRoute(ApiRoutes.Tasks.Delete, task.Id), new TaskRevisionRequest(task.Revision), ContractsJsonContext.Default.TaskRevisionRequest, Token);
        using var otherTrashed = await _server.Ui.Http.PostAsJsonAsync(TaskRoute(ApiRoutes.Tasks.Delete, other.Id), new TaskRevisionRequest(other.Revision), ContractsJsonContext.Default.TaskRevisionRequest, Token);

        using var purged = await _server.Ui.Http.DeleteAsync(TaskRoute(ApiRoutes.Tasks.ById, task.Id), Token);
        using var emptied = await _server.Ui.Http.DeleteAsync($"{ApiRoutes.Tasks.Trash}?repositoryId={_repository.Id}", Token);
        var trash = await _server.Ui.Http.GetFromJsonAsync(ApiRoutes.Tasks.Trash, ContractsJsonContext.Default.TaskPageResponse, Token);

        active.StatusCode.Should().Be(HttpStatusCode.Conflict);
        purged.StatusCode.Should().Be(HttpStatusCode.NoContent);
        emptied.StatusCode.Should().Be(HttpStatusCode.NoContent);
        trash!.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task Invalid_cursor_is_a_validation_problem()
    {
        using var response = await _server.Ui.GetAsync(ApiRoutes.Tasks.Archived + "?cursor=nope", Token);

        response.Should().BeProblem(LaneforgeErrorKind.Invalid, ErrorCodes.ValidationFailed);
    }

    [Fact]
    public async Task Labels_can_be_created_renamed_and_deleted()
    {
        using var created = await _server.Ui.Http.PostAsJsonAsync(Route(ApiRoutes.Repositories.Labels), new CreateTaskLabelRequest("bug", "#ff0000"), ContractsJsonContext.Default.CreateTaskLabelRequest, Token);
        var label = (await created.Content.ReadFromJsonAsync(ContractsJsonContext.Default.TaskLabelContract, Token))!;
        using var duplicate = await _server.Ui.Http.PostAsJsonAsync(Route(ApiRoutes.Repositories.Labels), new CreateTaskLabelRequest("bug", "#00ff00"), ContractsJsonContext.Default.CreateTaskLabelRequest, Token);
        using var renamed = await _server.Ui.Http.PatchAsJsonAsync(LabelRoute(label.Id), new UpdateTaskLabelRequest("defect"), ContractsJsonContext.Default.UpdateTaskLabelRequest, Token);
        using var deleted = await _server.Ui.Http.DeleteAsync(LabelRoute(label.Id), Token);
        var labels = await _server.Ui.Http.GetFromJsonAsync(Route(ApiRoutes.Repositories.Labels), ContractsJsonContext.Default.IReadOnlyListTaskLabelContract, Token);

        created.StatusCode.Should().Be(HttpStatusCode.Created);
        duplicate.Should().BeProblem(LaneforgeErrorKind.Conflict, ErrorCodes.TaskLabelNameTaken);
        (await renamed.Content.ReadFromJsonAsync(ContractsJsonContext.Default.TaskLabelContract, Token))!.Name.Should().Be("defect");
        deleted.StatusCode.Should().Be(HttpStatusCode.NoContent);
        labels.Should().BeEmpty();
    }

    [Fact]
    public async Task Start_lane_validates_the_branch_name()
    {
        var task = await CreateWithPrefixAsync();

        using var response = await _server.Ui.Http.PostAsJsonAsync(
            TaskRoute(ApiRoutes.Tasks.StartLane, task.Id),
            new StartTaskLaneRequest(_agent.Descriptor.Id.Value, "bad branch"),
            ContractsJsonContext.Default.StartTaskLaneRequest,
            Token);

        response.Should().BeProblem(LaneforgeErrorKind.Invalid, ErrorCodes.ValidationFailed);
    }

    [Fact]
    public async Task Start_lane_without_an_agent_links_the_lane_and_starts_nothing()
    {
        var task = await CreateWithPrefixAsync();

        using var response = await _server.Ui.Http.PostAsync(
            TaskRoute(ApiRoutes.Tasks.StartLane, task.Id),
            new StringContent($$"""{"laneId":"{{_lane.Id}}","startAgent":false}""", System.Text.Encoding.UTF8, "application/json"),
            Token);
        var started = (await response.Content.ReadFromJsonAsync(ContractsJsonContext.Default.StartTaskLaneResponse, Token))!;

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        started.LaneId.Should().Be(_lane.Id);
        started.SessionId.Should().BeNull();
        started.Task.LaneIds.Should().Equal(_lane.Id);
        _agent.Sessions.Created.Should().BeEmpty();
    }

    [Fact]
    public async Task Start_lane_links_the_additional_tasks_to_the_same_lane()
    {
        var first = await CreateWithPrefixAsync();
        using var created = await PostTaskAsync("Second");
        var second = (await created.Content.ReadFromJsonAsync(ContractsJsonContext.Default.TaskContract, Token))!;

        using var response = await _server.Ui.Http.PostAsJsonAsync(
            TaskRoute(ApiRoutes.Tasks.StartLane, first.Id),
            new StartTaskLaneRequest(null, null, LaneId: _lane.Id, StartAgent: false, AdditionalTaskIds: [second.Id, first.Id, second.Id]),
            ContractsJsonContext.Default.StartTaskLaneRequest,
            Token);
        var started = (await response.Content.ReadFromJsonAsync(ContractsJsonContext.Default.StartTaskLaneResponse, Token))!;

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        started.Task.Id.Should().Be(first.Id);
        started.Tasks.Select(task => task.Id).Should().Equal(first.Id, second.Id);
        started.Tasks.Should().AllSatisfy(task => task.LaneIds.Should().Equal(_lane.Id));
    }

    [Fact]
    public async Task Task_attachments_upload_list_serve_and_delete()
    {
        var task = await CreateWithPrefixAsync();
        using var body = new ByteArrayContent("hello"u8.ToArray());
        body.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("text/plain");

        using var uploaded = await _server.Ui.Http.PostAsync(TaskRoute(ApiRoutes.Tasks.Attachments, task.Id) + "?name=notes.txt", body, Token);
        var result = (await uploaded.Content.ReadFromJsonAsync(ContractsJsonContext.Default.UploadTaskAttachmentResponse, Token))!;
        var listed = await _server.Ui.Http.GetFromJsonAsync(TaskRoute(ApiRoutes.Tasks.Attachments, task.Id), ContractsJsonContext.Default.IReadOnlyListTaskAttachmentContract, Token);
        using var content = await _server.Ui.GetAsync(AttachmentRoute(ApiRoutes.Tasks.AttachmentContent, task.Id, result.Attachment.Id), Token);
        using var deleted = await _server.Ui.Http.DeleteAsync(AttachmentRoute(ApiRoutes.Tasks.AttachmentById, task.Id, result.Attachment.Id), Token);
        var after = (await deleted.Content.ReadFromJsonAsync(ContractsJsonContext.Default.TaskContract, Token))!;

        uploaded.StatusCode.Should().Be(HttpStatusCode.Created);
        result.Attachment.Should().Be(new TaskAttachmentContract(result.Attachment.Id, "notes.txt", "text/plain", 5));
        result.Task.Attachments.Should().Equal(result.Attachment);
        listed.Should().Equal(result.Attachment);
        content.StatusCode.Should().Be(HttpStatusCode.OK);
        content.Content.Headers.ContentType!.MediaType.Should().Be("application/octet-stream");
        content.Headers.GetValues("X-Content-Type-Options").Should().Contain("nosniff");
        (await content.Content.ReadAsStringAsync(Token)).Should().Be("hello");
        after.Attachments.Should().BeEmpty();
    }

    [Fact]
    public async Task Agent_routes_resolve_the_task_of_the_calling_session()
    {
        var task = await CreateWithPrefixAsync("- [ ] step");
        using var linked = await _server.Ui.Http.PostAsJsonAsync(TaskRoute(ApiRoutes.Tasks.Lanes, task.Id), new LinkTaskLaneRequest(_lane.Id), ContractsJsonContext.Default.LinkTaskLaneRequest, Token);
        linked.StatusCode.Should().Be(HttpStatusCode.OK);

        var read = await _server.Cli.Http.GetFromJsonAsync(AgentRoute(ApiRoutes.AgentTask.Current), ContractsJsonContext.Default.TaskContract, Token);
        using var checkedResponse = await _server.Cli.Http.PostAsJsonAsync(AgentRoute(ApiRoutes.AgentTask.CheckItem), new CheckTaskItemRequest(0, true), ContractsJsonContext.Default.CheckTaskItemRequest, Token);
        var checkedTask = (await checkedResponse.Content.ReadFromJsonAsync(ContractsJsonContext.Default.TaskContract, Token))!;
        using var patched = await _server.Cli.Http.PatchAsJsonAsync(AgentRoute(ApiRoutes.AgentTask.Current), new UpdateAgentTaskRequest(checkedTask.Revision, "By agent"), ContractsJsonContext.Default.UpdateAgentTaskRequest, Token);
        var patchedTask = (await patched.Content.ReadFromJsonAsync(ContractsJsonContext.Default.TaskContract, Token))!;
        using var created = await _server.Cli.Http.PostAsJsonAsync(AgentRoute(ApiRoutes.AgentTask.Collection), new CreateAgentTaskRequest("Follow-up", "found while working"), ContractsJsonContext.Default.CreateAgentTaskRequest, Token);
        var createdTask = (await created.Content.ReadFromJsonAsync(ContractsJsonContext.Default.TaskContract, Token))!;
        using var attach = await _server.Cli.Http.PostAsJsonAsync(AgentRoute(ApiRoutes.AgentTask.Attachments), new AttachAgentTaskFileRequest("../outside.txt"), ContractsJsonContext.Default.AttachAgentTaskFileRequest, Token);

        read!.Id.Should().Be(task.Id);
        read.LaneIds.Should().Equal(_lane.Id);
        checkedTask.Description.Should().Be("- [x] step");
        checkedTask.UpdatedBy.Should().Be(new TaskProvenanceContract(_session.Id, _agent.Descriptor.Id.Value, "feature"));
        patchedTask.Title.Should().Be("By agent");
        created.StatusCode.Should().Be(HttpStatusCode.Created);
        createdTask.Status.Should().Be(TaskStatusContract.Backlog);
        createdTask.CreatedBy!.SessionId.Should().Be(_session.Id);
        attach.Should().BeProblem(LaneforgeErrorKind.Invalid, ErrorCodes.TaskAttachmentPathOutsideLane);
    }

    [Fact]
    public async Task Agent_routes_report_unknown_sessions_and_lanes_without_task()
    {
        await CreateWithPrefixAsync();

        using var unknown = await _server.Cli.GetAsync($"{ApiRoutes.AgentTask.Current}?agentId={_agent.Descriptor.Id.Value}&sessionId=missing", Token);
        using var noTask = await _server.Cli.GetAsync(AgentRoute(ApiRoutes.AgentTask.Current), Token);
        using var fromUi = await _server.Ui.GetAsync(AgentRoute(ApiRoutes.AgentTask.Current), Token);

        unknown.Should().BeProblem(LaneforgeErrorKind.NotFound, ErrorCodes.TaskSessionUnknown);
        noTask.Should().BeProblem(LaneforgeErrorKind.NotFound, ErrorCodes.TaskLaneHasNoTask);
        fromUi.StatusCode.Should().NotBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Changes_stream_task_events()
    {
        await using var reader = _server.OpenEvents();
        await reader.Should().ReceiveEventAsync(ClientEventTypes.Ready, TestTimeouts.Default);

        var task = await CreateWithPrefixAsync();
        var updated = await reader.Should().ReceiveEventAsync(ClientEventTypes.TaskUpdated, TestTimeouts.Default);
        using var deleted = await _server.Ui.Http.PostAsJsonAsync(TaskRoute(ApiRoutes.Tasks.Delete, task.Id), new TaskRevisionRequest(task.Revision), ContractsJsonContext.Default.TaskRevisionRequest, Token);
        var removed = await reader.Should().ReceiveEventAsync(ClientEventTypes.TaskRemoved, TestTimeouts.Default);

        updated.Data.Should().Contain(task.Id.ToString());
        removed.Data.Should().Contain(task.Id.ToString()).And.Contain(_repository.Id.ToString());
    }

    private async Task<TaskContract> CreateWithPrefixAsync(string? description = null)
    {
        await _server.CommitAsync(work => work.Store.RepositoryTaskPrefixes.Add(new RepositoryTaskPrefixRecord { Id = Guid.NewGuid(), RepositoryId = _repository.Id, Prefix = "API", IsDefault = true }));
        using var response = await PostTaskAsync("Task", description);
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await response.Content.ReadFromJsonAsync(ContractsJsonContext.Default.TaskContract, Token))!;
    }

    private Task<HttpResponseMessage> PostTaskAsync(string title, string? description = null) =>
        _server.Ui.Http.PostAsJsonAsync(ApiRoutes.Tasks.Collection, new CreateTaskRequest(_repository.Id, title, description), ContractsJsonContext.Default.CreateTaskRequest, Token);

    private async Task<RepositoryContract> AddPrefixAsync(string prefix)
    {
        using var response = await _server.Ui.Http.PostAsJsonAsync(Route(ApiRoutes.Repositories.TaskPrefixes), new TaskPrefixRequest(prefix), ContractsJsonContext.Default.TaskPrefixRequest, Token);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync(ContractsJsonContext.Default.RepositoryContract, Token))!;
    }

    private string PrefixRoute(string prefix) => Route(ApiRoutes.Repositories.TaskPrefixById).Replace("{prefix}", prefix, StringComparison.Ordinal);

    private string Route(string template) => template.Replace("{repositoryId}", _repository.Id.ToString(), StringComparison.Ordinal);

    private static string TaskRoute(string template, Guid taskId) => TaskRoute(template, taskId.ToString());

    private static string TaskRoute(string template, string taskId) => template.Replace("{taskId}", taskId, StringComparison.Ordinal);

    private static string AttachmentRoute(string template, Guid taskId, Guid attachmentId) =>
        TaskRoute(template, taskId).Replace("{attachmentId}", attachmentId.ToString(), StringComparison.Ordinal);

    private static string LabelRoute(Guid labelId) => ApiRoutes.Labels.ById.Replace("{labelId}", labelId.ToString(), StringComparison.Ordinal);

    private string AgentRoute(string route) => $"{route}?agentId={_agent.Descriptor.Id.Value}&sessionId={ExternalSessionId}&cwd=%2Fworktrees%2Ffeature";
}
