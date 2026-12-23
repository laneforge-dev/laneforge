using System.Text;
using Laneforge.Agents.Exceptions;
using Laneforge.Agents.Models.Identity;
using Laneforge.App.Abstraction.Events;
using Laneforge.App.Attachments.Upload;
using Laneforge.App.IntegrationTests.Sessions.Support;
using Laneforge.App.IntegrationTests.Support;
using Laneforge.App.IntegrationTests.Workspaces.Support;
using Laneforge.App.Mediator;
using Laneforge.App.Persistence;
using Laneforge.App.Tasks.Archive;
using Laneforge.App.Tasks.Attachments.Upload;
using Laneforge.App.Tasks.Create;
using Laneforge.App.Tasks.Exceptions;
using Laneforge.App.Tasks.Get;
using Laneforge.App.Tasks.StartLane;
using Laneforge.App.Tasks.Update;
using Laneforge.App.Workspaces.Lanes;
using Laneforge.App.Workspaces.Lanes.Models;
using Laneforge.App.Workspaces.Repositories.TaskPrefixes.Add;
using Laneforge.Contracts.Tasks.Models;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Testing.Agents;
using Laneforge.Testing.Async;
using Mediator;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.App.IntegrationTests.Tasks;

public sealed class TaskStartLaneTests
{
    private readonly FakeAgent _agent = FakeAgent.Exclusive();

    [Fact]
    public async Task Start_lane_creates_and_links_a_lane_and_starts_the_session_with_the_task()
    {
        await using var world = await WorkspaceWorld.CreateAsync(builder => builder.WithFakeAgent(_agent));
        var task = await CreateTaskAsync(world, "Fix login", "Steps:\n- [ ] reproduce");
        var uploaded = await UploadAsync(world, task.Id, "shot.png");
        var current = await world.Harness.QueryAsync(new GetTaskQuery(task.Id));
        current = await world.Harness.SendAsync(new UpdateTaskCommand(task.Id, current.Revision, null, $"{current.Description}\n\n![shot](attachment:{uploaded})", null, null));

        var response = await world.Harness.SendAsync(Start(task.Id, "feature/login-fix", "Keep it small."));

        response.SessionError.Should().BeNull();
        response.SessionId.Should().NotBeNull();
        response.Task.Status.Should().Be(TaskStatusContract.InProgress);
        response.Task.LaneIds.Should().Equal(response.LaneId);
        var lane = await world.Harness.LoadAsync((store, token) => store.Lanes.FirstOrDefaultAsync(row => row.Id == response.LaneId, token));
        lane!.Branch.Should().Be("feature/login-fix");
        lane.Name.Should().Be("Fix login");
        var prompt = _agent.Sessions.Created.Should().ContainSingle().Subject.Sent.Should().ContainSingle().Subject;
        prompt.Text.Should().Be($"Task API-1: Fix login\n\nSteps:\n- [ ] reproduce\n\n![shot](shot.png)\n\nKeep it small.");
        prompt.Attachments.Should().ContainSingle().Which.Id.Should().Be(uploaded);
        var links = await world.Harness.LoadAsync((store, token) => store.SessionAttachments.Where(link => link.SessionId == response.SessionId).CountAsync(token));
        links.Should().Be(1);
        (await world.Harness.LoadAsync((store, token) => store.Attachments.CountAsync(token))).Should().Be(1);
    }

    [Fact]
    public async Task A_second_lane_from_the_same_task_shares_the_attachments_and_keeps_the_task_title_as_name()
    {
        await using var world = await WorkspaceWorld.CreateAsync(builder => builder.WithFakeAgent(_agent));
        var task = await CreateTaskAsync(world, "Task", "");
        var uploaded = await UploadAsync(world, task.Id, "notes.pdf");
        var first = await world.Harness.SendAsync(Start(task.Id, "work"));
        _agent.Sessions.Created[0].Complete();

        var second = await world.Harness.SendAsync(Start(task.Id, "lf/work"));

        second.SessionError.Should().BeNull();
        second.Task.LaneIds.Should().Equal(first.LaneId, second.LaneId);
        var names = await world.Harness.LoadAsync((store, token) => store.Lanes.Where(lane => lane.Id == first.LaneId || lane.Id == second.LaneId).ToListAsync(token));
        names.Select(lane => lane.Name).Should().BeEquivalentTo("Task", "Task");
        names.Select(lane => lane.Branch).Should().BeEquivalentTo("work", "lf/work");
        _agent.Sessions.Created[1].Sent.Single().Attachments.Should().ContainSingle().Which.Id.Should().Be(uploaded);
    }

    [Fact]
    public async Task A_session_that_fails_to_start_leaves_the_lane_with_an_error()
    {
        await using var world = await WorkspaceWorld.CreateAsync(builder => builder.WithFakeAgent(_agent));
        var task = await CreateTaskAsync(world, "Task", "");
        _agent.Sessions.FailNext(new AgentStartFailedException(_agent.Descriptor.Id, "cannot start", AgentFailure.From(new InvalidOperationException("boom"))));

        var response = await world.Harness.SendAsync(Start(task.Id, "broken"));

        response.SessionError.Should().NotBeNull();
        response.SessionError!.Code.Should().Be(ErrorCodes.AgentStartFailed);
        response.SessionId.Should().NotBeNull();
        response.Task.LaneIds.Should().Equal(response.LaneId);
        var session = await world.Harness.LoadAsync((store, token) => store.AgentSessions.FirstOrDefaultAsync(row => row.Id == response.SessionId, token));
        session!.Status.Should().Be(Laneforge.Contracts.Sessions.Models.AgentSessionStatusContract.Failed);
    }

    [Theory]
    [InlineData("has space")]
    [InlineData("-leading")]
    [InlineData("a..b")]
    [InlineData("ends/")]
    [InlineData("x.lock")]
    [InlineData("we~ird")]
    public async Task Invalid_branch_names_are_rejected_before_anything_is_created(string branch)
    {
        await using var world = await WorkspaceWorld.CreateAsync(builder => builder.WithFakeAgent(_agent));
        var task = await CreateTaskAsync(world, "Task", "");
        var lanes = await world.Harness.LoadAsync((store, token) => store.Lanes.CountAsync(token));

        var act = () => world.Harness.SendAsync(Start(task.Id, branch));

        (await act.Should().ThrowAsync<LaneforgeException>()).Which.ErrorCode.Should().Be(ErrorCodes.ValidationFailed);
        (await world.Harness.LoadAsync((store, token) => store.Lanes.CountAsync(token))).Should().Be(lanes);
    }

    [Fact]
    public async Task A_branch_that_exists_is_a_branch_name_field_error()
    {
        await using var world = await WorkspaceWorld.CreateAsync(builder => builder.WithFakeAgent(_agent));
        var task = await CreateTaskAsync(world, "Task", "");
        var lanes = await world.Harness.LoadAsync((store, token) => store.Lanes.CountAsync(token));

        var act = () => world.Harness.SendAsync(Start(task.Id, "main"));

        var error = (await act.Should().ThrowAsync<ValidationException>()).Which;
        error.FieldErrors.Should().ContainKey("branchName").WhoseValue.Should().ContainSingle("A branch with this name already exists.");
        error.FieldErrors.Should().NotContainKey("branch");
        (await world.Harness.LoadAsync((store, token) => store.Lanes.CountAsync(token))).Should().Be(lanes);
    }

    [Fact]
    public async Task Start_lane_in_an_existing_lane_links_it_and_sends_the_task_with_the_extra_attachments()
    {
        await using var world = await WorkspaceWorld.CreateAsync(builder => builder.WithFakeAgent(_agent));
        var task = await CreateTaskAsync(world, "Fix login", "Steps");
        var taskFile = await UploadAsync(world, task.Id, "shot.png");
        var lane = await world.CreateLaneAsync(task.RepositoryId, "my-lane");
        var extra = await UploadLooseAsync(world, "notes.txt");
        var lanes = await world.Harness.LoadAsync((store, token) => store.Lanes.CountAsync(token));

        var response = await world.Harness.SendAsync(new StartTaskLaneCommand([task.Id], _agent.Descriptor.Id.Value, null, null, "Use the notes.", null, null, lane.Id, [extra]));

        response.SessionError.Should().BeNull();
        response.LaneId.Should().Be(lane.Id);
        response.Task.LaneIds.Should().Equal(lane.Id);
        response.Task.Status.Should().Be(TaskStatusContract.InProgress);
        (await world.Harness.LoadAsync((store, token) => store.Lanes.CountAsync(token))).Should().Be(lanes);
        var prompt = _agent.Sessions.Created.Should().ContainSingle().Subject.Sent.Should().ContainSingle().Subject;
        prompt.Text.Should().Be("Task API-1: Fix login\n\nSteps\n\nUse the notes.");
        prompt.Attachments.Select(attachment => attachment.Id).Should().Equal(taskFile, extra);
    }

    [Fact]
    public async Task A_lane_and_a_branch_name_together_are_rejected()
    {
        await using var world = await WorkspaceWorld.CreateAsync(builder => builder.WithFakeAgent(_agent));
        var task = await CreateTaskAsync(world, "Task", "");
        var lane = await world.CreateLaneAsync(task.RepositoryId, "my-lane");

        var act = () => world.Harness.SendAsync(new StartTaskLaneCommand([task.Id], _agent.Descriptor.Id.Value, null, "feature/x", null, null, null, lane.Id));

        (await act.Should().ThrowAsync<LaneforgeException>()).Which.ErrorCode.Should().Be(ErrorCodes.ValidationFailed);
        _agent.Sessions.Created.Should().BeEmpty();
    }

    [Fact]
    public async Task Start_lane_without_an_agent_creates_the_named_lane_and_links_it()
    {
        await using var world = await WorkspaceWorld.CreateAsync(builder => builder.WithFakeAgent(_agent));
        var task = await CreateTaskAsync(world, "Fix login", "", TaskStatusContract.Todo);
        task.Status.Should().Be(TaskStatusContract.Todo);

        var response = await world.Harness.SendAsync(new StartTaskLaneCommand([task.Id], null, null, null, null, null, LaneName: "my-login-lane", StartAgent: false));

        response.SessionId.Should().BeNull();
        response.SessionError.Should().BeNull();
        response.Task.LaneIds.Should().Equal(response.LaneId);
        response.Task.Status.Should().Be(TaskStatusContract.InProgress);
        var lane = await world.Harness.LoadAsync((store, token) => store.Lanes.FirstOrDefaultAsync(row => row.Id == response.LaneId, token));
        lane!.Name.Should().Be("my-login-lane");
        lane.Branch.Should().Be("lf/api-1-my-login-lane");
        lane.Status.Should().Be(LaneStatus.Ready);
        _agent.Sessions.Created.Should().BeEmpty();
    }

    [Fact]
    public async Task A_lane_name_with_a_branch_name_uses_both()
    {
        await using var world = await WorkspaceWorld.CreateAsync(builder => builder.WithFakeAgent(_agent));
        var task = await CreateTaskAsync(world, "Task", "");

        var response = await world.Harness.SendAsync(new StartTaskLaneCommand([task.Id], null, null, "feature/x", null, null, LaneName: "Shiny name", StartAgent: false));

        var lane = await world.Harness.LoadAsync((store, token) => store.Lanes.FirstOrDefaultAsync(row => row.Id == response.LaneId, token));
        lane!.Name.Should().Be("Shiny name");
        lane.Branch.Should().Be("feature/x");
    }

    [Fact]
    public async Task Without_a_name_or_branch_the_lane_is_named_after_the_task_and_its_branch_uses_the_key()
    {
        await using var world = await WorkspaceWorld.CreateAsync(builder => builder.WithFakeAgent(_agent));
        var task = await CreateTaskAsync(world, "Fix the login: redirect loop", "");

        var first = await world.Harness.SendAsync(new StartTaskLaneCommand([task.Id], null, null, null, null, null, StartAgent: false));
        var second = await world.Harness.SendAsync(new StartTaskLaneCommand([task.Id], null, null, null, null, null, StartAgent: false));

        var lanes = await world.Harness.LoadAsync((store, token) => store.Lanes.Where(row => row.Id == first.LaneId || row.Id == second.LaneId).ToListAsync(token));
        lanes.Select(lane => lane.Name).Should().Equal("Fix the login: redirect loop", "Fix the login: redirect loop");
        lanes.Single(lane => lane.Id == first.LaneId).Branch.Should().Be("lf/api-1-fix-the-login-redirect-loop");
        lanes.Single(lane => lane.Id == second.LaneId).Branch.Should().Be("lf/api-1-fix-the-login-redirect-loop-2");
    }

    [Fact]
    public async Task A_taken_branch_name_for_a_task_lane_is_a_field_error()
    {
        await using var world = await WorkspaceWorld.CreateAsync(builder => builder.WithFakeAgent(_agent));
        var task = await CreateTaskAsync(world, "Task", "");
        await world.Harness.SendAsync(new StartTaskLaneCommand([task.Id], null, null, "feature/x", null, null, StartAgent: false));

        var act = () => world.Harness.SendAsync(new StartTaskLaneCommand([task.Id], null, null, "feature/x", null, null, StartAgent: false));

        var error = (await act.Should().ThrowAsync<ValidationException>()).Which;
        error.FieldErrors.Should().ContainKey("branchName");
    }

    [Fact]
    public async Task A_link_that_fails_removes_the_lane_it_created()
    {
        var archiver = new ArchiveWhenLanesChange();
        await using var world = await WorkspaceWorld.CreateAsync(builder => builder.WithFakeAgent(_agent).WithServices(services =>
            services.AddScoped<IEventHandler<LanesChanged>>(provider => new ArchiveOnLanesChanged(archiver, provider.GetRequiredService<IMediator>()))));
        var task = await CreateTaskAsync(world, "Task", "");
        archiver.TaskId = task.Id;

        var act = () => world.Harness.SendAsync(new StartTaskLaneCommand([task.Id], null, null, null, null, null, LaneName: "doomed", StartAgent: false));

        await act.Should().ThrowAsync<LaneforgeException>();
        var lane = await world.Harness.LoadAsync((store, token) => store.Lanes.FirstOrDefaultAsync(row => row.Name == "doomed", token));
        lane.Should().NotBeNull();
        await Eventually.UntilAsync(async _ =>
        {
            await world.Harness.ProcessDeletionsAsync();
            return (await world.Harness.LoadAsync((store, token) => store.Lanes.FirstOrDefaultAsync(row => row.Id == lane!.Id, token)))?.Status == LaneStatus.Deleted;
        }, cancellationToken: TestContext.Current.CancellationToken);
        (await world.Harness.LoadAsync((store, token) => store.TaskLanes.CountAsync(token))).Should().Be(0);
        _agent.Sessions.Created.Should().BeEmpty();
    }

    [Fact]
    public async Task Start_lane_with_several_tasks_links_them_all_and_sends_them_in_one_prompt()
    {
        await using var world = await WorkspaceWorld.CreateAsync(builder => builder.WithFakeAgent(_agent));
        var first = await CreateTaskAsync(world, "Fix login", "Steps", TaskStatusContract.Todo);
        var second = await world.Harness.SendAsync(new CreateTaskCommand(first.RepositoryId, "Add logout", "More steps", TaskStatusContract.Todo, null, null));
        var firstFile = await UploadAsync(world, first.Id, "shot.png");
        var secondFile = await UploadAsync(world, second.Id, "notes.pdf");

        var response = await world.Harness.SendAsync(new StartTaskLaneCommand([first.Id, second.Id], _agent.Descriptor.Id.Value, null, "feature/auth", "Keep it small.", null));

        response.SessionError.Should().BeNull();
        response.Task.Id.Should().Be(first.Id);
        response.Tasks.Select(task => task.Id).Should().Equal(first.Id, second.Id);
        response.Tasks.Should().AllSatisfy(task =>
        {
            task.LaneIds.Should().Equal(response.LaneId);
            task.Status.Should().Be(TaskStatusContract.InProgress);
        });
        (await world.Harness.LoadAsync((store, token) => store.TaskLanes.Where(link => link.LaneId == response.LaneId).CountAsync(token))).Should().Be(2);
        var prompt = _agent.Sessions.Created.Should().ContainSingle().Subject.Sent.Should().ContainSingle().Subject;
        prompt.Text.Should().Be("Task API-1: Fix login\n\nSteps\n\n---\n\nTask API-2: Add logout\n\nMore steps\n\n---\n\nKeep it small.");
        prompt.Attachments.Select(attachment => attachment.Id).Should().Equal(firstFile, secondFile);
    }

    [Fact]
    public async Task A_second_link_that_fails_unlinks_the_first_task_and_removes_the_lane()
    {
        var archiver = new ArchiveWhenLanesChange();
        await using var world = await WorkspaceWorld.CreateAsync(builder => builder.WithFakeAgent(_agent).WithServices(services =>
            services.AddScoped<IEventHandler<LanesChanged>>(provider => new ArchiveOnLanesChanged(archiver, provider.GetRequiredService<IMediator>()))));
        var first = await CreateTaskAsync(world, "First", "", TaskStatusContract.Todo);
        var second = await world.Harness.SendAsync(new CreateTaskCommand(first.RepositoryId, "Second", "", TaskStatusContract.Todo, null, null));
        archiver.TaskId = second.Id;

        var act = () => world.Harness.SendAsync(new StartTaskLaneCommand([first.Id, second.Id], null, null, null, null, null, LaneName: "doomed", StartAgent: false));

        await act.Should().ThrowAsync<LaneforgeException>();
        var lane = await world.Harness.LoadAsync((store, token) => store.Lanes.FirstOrDefaultAsync(row => row.Name == "doomed", token));
        lane.Should().NotBeNull();
        (await world.Harness.LoadAsync((store, token) => store.TaskLanes.CountAsync(token))).Should().Be(0);
        var current = await world.Harness.QueryAsync(new GetTaskQuery(first.Id));
        current.LaneIds.Should().BeEmpty();
        current.Status.Should().Be(TaskStatusContract.Todo);
        await Eventually.UntilAsync(async _ =>
        {
            await world.Harness.ProcessDeletionsAsync();
            return (await world.Harness.LoadAsync((store, token) => store.Lanes.FirstOrDefaultAsync(row => row.Id == lane!.Id, token)))?.Status == LaneStatus.Deleted;
        }, cancellationToken: TestContext.Current.CancellationToken);
        _agent.Sessions.Created.Should().BeEmpty();
    }

    [Fact]
    public async Task Tasks_from_different_repositories_are_rejected_before_anything_is_created()
    {
        await using var world = await WorkspaceWorld.CreateAsync(builder => builder.WithFakeAgent(_agent));
        var first = await CreateTaskAsync(world, "First", "");
        var otherRepository = Seed.Repository("/other-repo");
        await world.Harness.CommitAsync(work =>
        {
            work.Store.Repositories.Add(otherRepository);
            work.Store.RepositoryTaskPrefixes.Add(Seed.TaskPrefix(otherRepository.Id, "WEB"));
        });
        var other = await world.Harness.SendAsync(new CreateTaskCommand(otherRepository.Id, "Other", "", null, null, null));
        var lanes = await world.Harness.LoadAsync((store, token) => store.Lanes.CountAsync(token));

        var act = () => world.Harness.SendAsync(new StartTaskLaneCommand([first.Id, other.Id], _agent.Descriptor.Id.Value, null, "feature/x", null, null));

        (await act.Should().ThrowAsync<TaskOtherRepositoryException>()).Which.ErrorCode.Should().Be(ErrorCodes.TaskOtherRepository);
        (await world.Harness.LoadAsync((store, token) => store.Lanes.CountAsync(token))).Should().Be(lanes);
        (await world.Harness.LoadAsync((store, token) => store.TaskLanes.CountAsync(token))).Should().Be(0);
        _agent.Sessions.Created.Should().BeEmpty();
    }

    [Fact]
    public async Task An_empty_task_list_is_rejected()
    {
        await using var world = await WorkspaceWorld.CreateAsync(builder => builder.WithFakeAgent(_agent));

        var act = () => world.Harness.SendAsync(new StartTaskLaneCommand([], _agent.Descriptor.Id.Value, null, "feature/x", null, null));

        (await act.Should().ThrowAsync<LaneforgeException>()).Which.ErrorCode.Should().Be(ErrorCodes.ValidationFailed);
    }

    [Fact]
    public void Prompt_for_several_tasks_separates_them_and_the_instructions()
    {
        TaskPrompt.Build([new TaskPromptPart(null, " One ", " "), new TaskPromptPart("API-2", "Two", " Body ")], [], "  ")
            .Should().Be("Task One\n\n---\n\nTask API-2: Two\n\nBody");
    }

    [Fact]
    public void Prompt_for_one_task_in_a_list_matches_the_single_task_prompt()
    {
        TaskPrompt.Build([new TaskPromptPart("API-1", "Title", "Body")], [], "Do it.")
            .Should().Be(TaskPrompt.Build("API-1", "Title", "Body", [], "Do it."))
            .And.Be("Task API-1: Title\n\nBody\n\nDo it.");
    }

    [Fact]
    public void Prompt_without_key_or_sections_is_just_the_title()
    {
        TaskPrompt.Build(null, " Title ", "  ", [], null).Should().Be("Task Title");
    }

    private StartTaskLaneCommand Start(Guid taskId, string branch, string? instructions = null) =>
        new([taskId], _agent.Descriptor.Id.Value, null, branch, instructions, null);

    private static async Task<TaskContract> CreateTaskAsync(WorkspaceWorld world, string title, string description, TaskStatusContract? status = null)
    {
        var repository = await world.RegisterAsync();
        await world.Harness.SendAsync(new AddTaskPrefixCommand(repository.Id, "API"));
        return await world.Harness.SendAsync(new CreateTaskCommand(repository.Id, title, description, status, null, null));
    }

    private sealed class ArchiveWhenLanesChange
    {
        public Guid? TaskId { get; set; }
    }

    private sealed class ArchiveOnLanesChanged(ArchiveWhenLanesChange archiver, IMediator mediator) : IEventHandler<LanesChanged>
    {
        public async ValueTask HandleAsync(LanesChanged @event, CancellationToken cancellationToken)
        {
            if (archiver.TaskId is not { } taskId)
            {
                return;
            }

            archiver.TaskId = null;
            var task = await mediator.Send(new GetTaskQuery(taskId), cancellationToken);
            await mediator.Send(new ArchiveTaskCommand(taskId, task.Revision), cancellationToken);
        }
    }

    private static async Task<Guid> UploadAsync(WorkspaceWorld world, Guid taskId, string name)
    {
        using var content = new MemoryStream(Encoding.UTF8.GetBytes("content of " + name));
        var uploaded = await world.Harness.SendAsync(new UploadTaskAttachmentCommand(taskId, name, null, content.Length, content));
        return uploaded.Attachment.Id;
    }

    private static async Task<Guid> UploadLooseAsync(WorkspaceWorld world, string name)
    {
        using var content = new MemoryStream(Encoding.UTF8.GetBytes("content of " + name));
        var uploaded = await world.Harness.SendAsync(new UploadAttachmentCommand(name, null, content.Length, content));
        return uploaded.Id;
    }
}
