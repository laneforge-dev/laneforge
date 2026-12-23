using System.Diagnostics;
using System.Text;
using Laneforge.App.Attachments;
using Laneforge.App.Attachments.Sweep;
using Laneforge.App.IntegrationTests.Sessions.Support;
using Laneforge.App.IntegrationTests.Support;
using Laneforge.App.Persistence;
using Laneforge.App.Sessions.Models;
using Laneforge.App.Tasks.Agent;
using Laneforge.App.Tasks.Agent.Attach;
using Laneforge.App.Tasks.Attachments.Content;
using Laneforge.App.Tasks.Attachments.Delete;
using Laneforge.App.Tasks.Attachments.List;
using Laneforge.App.Tasks.Attachments.Upload;
using Laneforge.App.Tasks.Create;
using Laneforge.App.Tasks.Delete;
using Laneforge.App.Tasks.Exceptions;
using Laneforge.App.Tasks.Get;
using Laneforge.App.Tasks.Lanes.Link;
using Laneforge.App.Tasks.Retention;
using Laneforge.App.Tasks.StartLane;
using Laneforge.App.Tasks.Update;
using Laneforge.App.Workspaces.Lanes.Models;
using Laneforge.App.Workspaces.Repositories.Models;
using Laneforge.Contracts.Events;
using Laneforge.Contracts.Sessions.Models;
using Laneforge.Contracts.Tasks.Models;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Testing.Agents;
using Laneforge.Testing.Assertions;
using Laneforge.Testing.Files;
using Laneforge.Testing.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.App.IntegrationTests.Tasks;

public sealed class TaskAttachmentTests : IAsyncLifetime
{
    private const string ExternalSessionId = "ext-attach";
    private readonly FakeAgent _agent = FakeAgent.Exclusive();
    private readonly AppHarness _harness;
    private readonly string _root = Path.Combine(Path.GetTempPath(), "laneforge-ta-" + Guid.NewGuid().ToString("N"));
    private RepositoryRecord _repository = null!;
    private LaneRecord _lane = null!;
    private AgentSessionRecord _session = null!;

    public TaskAttachmentTests()
    {
        _harness = AppHarness.Create().WithFakeAgent(_agent).Build();
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private string Worktree => Path.Combine(_root, "worktree");

    public async ValueTask InitializeAsync()
    {
        Directory.CreateDirectory(Worktree);
        await _harness.InitializeAsync();
        _repository = Seed.Repository();
        _lane = Seed.Lane(_repository.Id, "feature");
        _lane.WorktreePath = Worktree;
        _session = Seed.Session(_repository.Id, _lane.Id);
        _session.AgentId = _agent.Descriptor.Id;
        _session.ExternalSessionId = ExternalSessionId;
        _session.Cwd = Worktree;
        await _harness.CommitAsync(work =>
        {
            work.Store.Repositories.Add(_repository);
            work.Store.RepositoryTaskPrefixes.Add(Seed.TaskPrefix(_repository.Id, "API"));
            work.Store.Lanes.Add(Seed.Lane(_repository.Id, "main", kind: LaneKind.Main));
            work.Store.Lanes.Add(_lane);
            work.Store.AgentSessions.Add(_session);
        });
    }

    public async ValueTask DisposeAsync()
    {
        await _harness.DisposeAsync();
        TestDirectory.Delete(_root);
    }

    [Fact]
    public async Task Uploaded_files_are_listed_on_the_task_served_and_removed()
    {
        var task = await CreateAsync();

        var uploaded = await UploadAsync(task.Id, "shot.png", "image/png", "png bytes");
        var listed = await _harness.QueryAsync(new GetTaskAttachmentsQuery(task.Id));
        var content = await _harness.QueryAsync(new GetTaskAttachmentContentQuery(task.Id, uploaded.Attachment.Id));
        string text;
        using (var reader = new StreamReader(content.Content))
        {
            text = await reader.ReadToEndAsync(Token);
        }

        uploaded.Attachment.Should().Be(new TaskAttachmentContract(uploaded.Attachment.Id, "shot.png", "image/png", 9));
        uploaded.Task.Attachments.Should().Equal(uploaded.Attachment);
        uploaded.Task.Revision.Should().Be(task.Revision + 1);
        listed.Should().Equal(uploaded.Attachment);
        content.IsImage.Should().BeTrue();
        text.Should().Be("png bytes");
        _harness.ClientEvents.Should().HavePublished<TaskUpdated>(updated => updated.Task.Attachments.Count == 1);

        var removed = await _harness.SendAsync(new DeleteTaskAttachmentCommand(task.Id, uploaded.Attachment.Id));
        var missing = () => _harness.QueryAsync(new GetTaskAttachmentContentQuery(task.Id, uploaded.Attachment.Id));
        var again = () => _harness.SendAsync(new DeleteTaskAttachmentCommand(task.Id, uploaded.Attachment.Id));

        removed.Attachments.Should().BeEmpty();
        (await missing.Should().ThrowAsync<LaneforgeException>()).Which.ErrorCode.Should().Be(ErrorCodes.AttachmentNotFound);
        (await again.Should().ThrowAsync<LaneforgeException>()).Which.ErrorCode.Should().Be(ErrorCodes.AttachmentNotFound);
    }

    [Fact]
    public async Task Removing_an_attachment_removes_its_references_from_the_description()
    {
        var task = await CreateAsync();
        var shot = await UploadAsync(task.Id, "shot.png", "image/png", "png");
        var notes = await UploadAsync(task.Id, "notes.txt", "text/plain", "notes");
        var description = $"Intro  \nnext line\n\n![shot.png](attachment:{shot.Attachment.Id})\n\nSee [notes.txt](attachment:{notes.Attachment.Id}) and ![shot.png](attachment:{shot.Attachment.Id}) here.\n\nOutro";
        var edited = await _harness.SendAsync(new UpdateTaskCommand(task.Id, notes.Task.Revision, null, description, null, null));

        var removed = await _harness.SendAsync(new DeleteTaskAttachmentCommand(task.Id, shot.Attachment.Id));

        removed.Description.Should().Be($"Intro  \nnext line\n\nSee [notes.txt](attachment:{notes.Attachment.Id}) and  here.\n\nOutro");
        removed.Attachments.Should().Equal(notes.Attachment);
        removed.Revision.Should().Be(edited.Revision + 1);
    }

    [Fact]
    public async Task Upload_reuses_the_attachment_limits()
    {
        var task = await CreateAsync();
        using var empty = new MemoryStream();

        var act = () => _harness.SendAsync(new UploadTaskAttachmentCommand(task.Id, "empty.txt", null, 0, empty));
        var tooLarge = () => _harness.SendAsync(new UploadTaskAttachmentCommand(task.Id, "big.bin", null, UploadTaskAttachmentCommand.MaxFileBytes + 1, empty));

        (await act.Should().ThrowAsync<LaneforgeException>()).Which.ErrorCode.Should().Be(ErrorCodes.AttachmentRejected);
        (await tooLarge.Should().ThrowAsync<LaneforgeException>()).Which.ErrorCode.Should().Be(ErrorCodes.AttachmentRejected);
    }

    [Fact]
    public async Task Purging_a_task_removes_its_attachment_links_and_the_sweep_removes_the_file()
    {
        var task = await CreateAsync();
        var uploaded = await UploadAsync(task.Id, "a.txt", "text/plain", "a");
        await _harness.SendAsync(new DeleteTaskCommand(task.Id, uploaded.Task.Revision));
        _harness.Time.Advance(TimeSpan.FromDays(15));

        await RunAsync<TaskTrashPurger>();
        await RunAsync<AttachmentSweeper>();

        (await _harness.LoadAsync((store, token) => store.TaskAttachments.CountAsync(token))).Should().Be(0);
        (await _harness.LoadAsync((store, token) => store.Attachments.CountAsync(token))).Should().Be(0);
    }

    [Fact]
    public async Task Agent_attaches_a_worktree_file_and_can_inline_it()
    {
        var task = await LinkedTaskAsync("Intro");
        Directory.CreateDirectory(Path.Combine(Worktree, "out"));
        await File.WriteAllTextAsync(Path.Combine(Worktree, "out", "shot.png"), "png", Token);

        var attached = await _harness.SendAsync(new AttachAgentTaskFileCommand(Caller(), "out/shot.png", true));

        var attachment = attached.Attachments.Should().ContainSingle().Subject;
        attachment.Name.Should().Be("shot.png");
        attachment.MediaType.Should().Be("image/png");
        attached.Description.Should().Be($"Intro\n\n![shot.png](attachment:{attachment.Id})");
        attached.UpdatedBy!.SessionId.Should().Be(_session.Id);
        attached.Revision.Should().Be(task.Revision + 1);
    }

    [Fact]
    public async Task Agent_inlines_a_file_that_is_not_an_image_as_a_link()
    {
        await LinkedTaskAsync("Intro");
        await File.WriteAllTextAsync(Path.Combine(Worktree, "notes.txt"), "notes", Token);

        var attached = await _harness.SendAsync(new AttachAgentTaskFileCommand(Caller(), "notes.txt", true));

        var attachment = attached.Attachments.Should().ContainSingle().Subject;
        attached.Description.Should().Be($"Intro\n\n[notes.txt](attachment:{attachment.Id})");
    }

    [Fact]
    public async Task Agent_attach_without_inline_keeps_the_description()
    {
        var task = await LinkedTaskAsync("Intro");
        await File.WriteAllTextAsync(Path.Combine(Worktree, "notes.txt"), "notes", Token);

        var attached = await _harness.SendAsync(new AttachAgentTaskFileCommand(Caller(), Path.Combine(Worktree, "notes.txt"), false));

        attached.Description.Should().Be(task.Description);
        attached.Attachments.Should().ContainSingle().Which.Name.Should().Be("notes.txt");
    }

    [Fact]
    public async Task Agent_attach_rejects_paths_outside_the_worktree_and_missing_files()
    {
        await LinkedTaskAsync("Intro");
        var outside = Path.Combine(_root, "secret.txt");
        await File.WriteAllTextAsync(outside, "secret", Token);

        var escape = () => _harness.SendAsync(new AttachAgentTaskFileCommand(Caller(), "../secret.txt", false));
        var absolute = () => _harness.SendAsync(new AttachAgentTaskFileCommand(Caller(), outside, false));
        var missing = () => _harness.SendAsync(new AttachAgentTaskFileCommand(Caller(), "nope.txt", false));

        (await escape.Should().ThrowAsync<TaskAttachmentPathOutsideLaneException>()).Which.ErrorCode.Should().Be(ErrorCodes.TaskAttachmentPathOutsideLane);
        await absolute.Should().ThrowAsync<TaskAttachmentPathOutsideLaneException>();
        (await missing.Should().ThrowAsync<TaskAttachmentFileNotFoundException>()).Which.ErrorCode.Should().Be(ErrorCodes.TaskAttachmentFileNotFound);
        (await _harness.LoadAsync((store, token) => store.Attachments.CountAsync(token))).Should().Be(0);
    }

    [Fact]
    public async Task Agent_attach_rejects_a_linked_file_that_points_outside_the_worktree()
    {
        await LinkedTaskAsync("Intro");
        CreateFileLink(Path.Combine(Worktree, "link.txt"), Path.Combine(await OutsideFolderAsync(), "secret.txt"));

        await AssertOutsideLaneAsync("link.txt");
    }

    [Fact]
    public async Task Agent_attach_rejects_a_file_below_a_linked_folder_that_points_outside_the_worktree()
    {
        await LinkedTaskAsync("Intro");
        CreateFolderLink(Path.Combine(Worktree, "folder"), await OutsideFolderAsync());

        await AssertOutsideLaneAsync("folder/secret.txt");
        await AssertOutsideLaneAsync(Path.Combine(Worktree, "folder", "secret.txt"));
    }

    [Fact]
    public async Task Agent_attach_rejects_a_file_below_a_chain_of_linked_folders()
    {
        await LinkedTaskAsync("Intro");
        CreateFolderLink(Path.Combine(Worktree, "folder"), await OutsideFolderAsync());
        CreateFolderLink(Path.Combine(Worktree, "chain"), Path.Combine(Worktree, "folder"));

        await AssertOutsideLaneAsync("chain/secret.txt");
    }

    [Fact]
    public async Task Agent_attach_rejects_a_file_below_a_junction_that_points_outside_the_worktree()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Junctions exist only on Windows.");
        await LinkedTaskAsync("Intro");
        var junction = Path.Combine(Worktree, "folder");
        await CreateJunctionAsync(junction, await OutsideFolderAsync());

        try
        {
            await AssertOutsideLaneAsync("folder/secret.txt");
        }
        finally
        {
            Directory.Delete(junction);
        }
    }

    [Fact]
    public async Task Agent_attach_rejects_a_link_loop()
    {
        await LinkedTaskAsync("Intro");
        CreateFolderLink(Path.Combine(Worktree, "first"), Path.Combine(Worktree, "second"));
        CreateFolderLink(Path.Combine(Worktree, "second"), Path.Combine(Worktree, "first"));

        await AssertOutsideLaneAsync("first/secret.txt");
    }

    [Fact]
    public async Task Agent_attaches_a_linked_file_that_stays_inside_the_worktree()
    {
        await LinkedTaskAsync("Intro");
        await File.WriteAllTextAsync(Path.Combine(Worktree, "notes.txt"), "notes", Token);
        CreateFileLink(Path.Combine(Worktree, "link.txt"), "notes.txt");

        var attached = await _harness.SendAsync(new AttachAgentTaskFileCommand(Caller(), "link.txt", false));

        var attachment = attached.Attachments.Should().ContainSingle().Subject;
        attachment.Name.Should().Be("link.txt");
        attachment.SizeBytes.Should().Be(5);
    }

    [Fact]
    public async Task Agent_attaches_files_when_the_lane_root_itself_is_a_link()
    {
        await LinkedTaskAsync("Intro");
        await File.WriteAllTextAsync(Path.Combine(Worktree, "notes.txt"), "notes", Token);
        var alias = Path.Combine(_root, "alias");
        CreateFolderLink(alias, Worktree);
        _lane.WorktreePath = alias;
        await _harness.CommitAsync(work => work.Store.Lanes.Update(_lane));

        await _harness.SendAsync(new AttachAgentTaskFileCommand(Caller(), "notes.txt", false));
        var attached = await _harness.SendAsync(new AttachAgentTaskFileCommand(Caller(), Path.Combine(Worktree, "notes.txt"), false));

        attached.Attachments.Should().HaveCount(2);
        CreateFolderLink(Path.Combine(Worktree, "folder"), await OutsideFolderAsync());
        var escape = () => _harness.SendAsync(new AttachAgentTaskFileCommand(Caller(), "folder/secret.txt", false));
        await escape.Should().ThrowAsync<TaskAttachmentPathOutsideLaneException>();
    }

    [Fact]
    public async Task Agent_attaches_a_file_from_a_worktree_that_is_reached_through_a_link()
    {
        await LinkedTaskAsync("Intro");
        await File.WriteAllTextAsync(Path.Combine(Worktree, "notes.txt"), "notes", Token);
        var alias = Path.Combine(_root, "alias");
        CreateFolderLink(alias, Worktree);

        var attached = await _harness.SendAsync(new AttachAgentTaskFileCommand(Caller(), Path.Combine(alias, "notes.txt"), false));

        attached.Attachments.Should().ContainSingle().Which.Name.Should().Be("notes.txt");
    }

    [Fact]
    public async Task Agent_tools_use_the_first_task_by_position_on_a_lane_with_several_tasks()
    {
        var created = new[] { await CreateAsync(), await CreateAsync(), await CreateAsync() };
        var requested = created.OrderByDescending(task => task.Id).Select(task => task.Id).ToArray();
        await _harness.SendAsync(new StartTaskLaneCommand(requested, null, null, null, null, null, LaneId: _lane.Id, StartAgent: false));
        await File.WriteAllTextAsync(Path.Combine(Worktree, "notes.txt"), "notes", Token);

        var attached = await _harness.SendAsync(new AttachAgentTaskFileCommand(Caller(), "notes.txt", false));

        attached.Id.Should().Be(requested[0]);
    }

    private static void CreateFileLink(string path, string target) => CreateLink(() => File.CreateSymbolicLink(path, target));

    private static void CreateFolderLink(string path, string target) => CreateLink(() => Directory.CreateSymbolicLink(path, target));

    private static void CreateLink(Action create)
    {
        try
        {
            create();
        }
        catch (IOException) when (OperatingSystem.IsWindows())
        {
            Assert.Skip("Creating symbolic links needs developer mode on Windows.");
        }
    }

    private static async Task CreateJunctionAsync(string path, string target)
    {
        using var process = Process.Start(new ProcessStartInfo("cmd.exe", ["/c", "mklink", "/J", path, target]) { CreateNoWindow = true })!;
        await process.WaitForExitAsync(Token);
        process.ExitCode.Should().Be(0);
    }

    private async Task<string> OutsideFolderAsync()
    {
        var outside = Directory.CreateDirectory(Path.Combine(_root, "outside")).FullName;
        await File.WriteAllTextAsync(Path.Combine(outside, "secret.txt"), "secret", Token);
        return outside;
    }

    private async Task AssertOutsideLaneAsync(string path)
    {
        var attach = () => _harness.SendAsync(new AttachAgentTaskFileCommand(Caller(), path, false));

        await attach.Should().ThrowAsync<TaskAttachmentPathOutsideLaneException>();
        (await _harness.LoadAsync((store, token) => store.Attachments.CountAsync(token))).Should().Be(0);
    }

    private AgentCaller Caller() => new(_agent.Descriptor.Id.Value, ExternalSessionId, Worktree);

    private async Task<TaskContract> LinkedTaskAsync(string description)
    {
        var task = await _harness.SendAsync(new CreateTaskCommand(_repository.Id, "Task", description, null, null, null));
        await _harness.SendAsync(new LinkTaskLaneCommand(task.Id, _lane.Id));
        return await _harness.QueryAsync(new GetTaskQuery(task.Id));
    }

    private Task<TaskContract> CreateAsync() => _harness.SendAsync(new CreateTaskCommand(_repository.Id, "Task", null, null, null, null));

    private async Task<Laneforge.Contracts.Tasks.Responses.UploadTaskAttachmentResponse> UploadAsync(Guid taskId, string name, string mediaType, string text)
    {
        using var content = new MemoryStream(Encoding.UTF8.GetBytes(text));
        return await _harness.SendAsync(new UploadTaskAttachmentCommand(taskId, name, mediaType, content.Length, content));
    }

    private async Task RunAsync<TJob>()
        where TJob : class, Laneforge.App.Abstraction.Jobs.IJobService
    {
        await using var scope = _harness.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<TJob>().RunAsync(Token);
    }
}
