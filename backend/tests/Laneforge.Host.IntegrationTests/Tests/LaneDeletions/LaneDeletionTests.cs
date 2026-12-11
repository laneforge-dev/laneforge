using System.Runtime.Versioning;
using System.Text.Json;
using Laneforge.Contracts.Features.Events.Models;
using Laneforge.Contracts.Features.PendingInputs.Models;
using Laneforge.Contracts.Features.LaneDeletions.Endpoints.DeleteLane;
using Laneforge.Contracts.Features.SessionImports.Models;

namespace Laneforge.Host.IntegrationTests.Tests.LaneDeletions;

public sealed class LaneDeletionTests
{
    private const string MainLane = "main";
    private static readonly TimeSpan WaitTimeout = TimeSpan.FromSeconds(20);
    private static readonly DeleteLaneRequest ChatOnly = new(false, false, false);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task DeleteMainLane_Should_RemoveTranscriptRowsAndAttachments_And_KeepAgentFilesUnlessAsked()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var externalId = await WriteFinishedClaudeLogAsync(server, repository.Path, "Review main", TimeSpan.FromHours(1));
        var subagents = Directory.CreateDirectory(Path.Combine(Path.GetDirectoryName(ClaudeLog(server, repository.Path, externalId))!, externalId, "subagents"));
        var history = Directory.CreateDirectory(Path.Combine(server.ClaudeHomePath, "file-history", externalId));
        var session = await ImportClaudeAsync(server, externalId);
        var attachments = Directory.CreateDirectory(Path.Combine(AttachmentRoot(server), session.ToString("N")));
        await File.WriteAllTextAsync(Path.Combine(attachments.FullName, "note.txt"), "x", Token);

        var preview = await LaneDeletionApi.PreviewAsync(server.Client, registered.Id, MainLane, Token);
        var result = await LaneDeletionApi.DeleteAsync(server.Client, registered.Id, MainLane, ChatOnly, Token);

        preview.IsMain.Should().BeTrue();
        preview.CanRemoveWorktree.Should().BeFalse();
        var run = preview.Runs.Should().ContainSingle().Subject;
        run.Id.Should().Be(session);
        run.Running.Should().BeFalse();
        run.Transcripts.Should().BeEquivalentTo([ClaudeLog(server, repository.Path, externalId), subagents.Parent!.FullName]);
        run.AgentFiles.Should().ContainSingle().Which.Should().Be(history.FullName);
        run.Attachments.Should().Be(1);
        result.Should().Be(new Contracts.Features.LaneDeletions.Models.LaneDeletionResultContract(1, 0, false));
        File.Exists(ClaudeLog(server, repository.Path, externalId)).Should().BeFalse();
        Directory.Exists(subagents.FullName).Should().BeFalse();
        Directory.Exists(attachments.FullName).Should().BeFalse();
        Directory.Exists(history.FullName).Should().BeTrue();
        (await AgentApi.ListSessionsAsync(server.Client, Token)).Should().BeEmpty();
        repository.Git(repository.Path, "rev-parse", "--abbrev-ref", "HEAD").Trim().Should().Be("main");
    }

    [Fact]
    public async Task DeleteLane_Should_RemoveAgentFiles_When_Asked()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var externalId = await WriteFinishedClaudeLogAsync(server, repository.Path, "Clean up", TimeSpan.FromHours(1));
        var history = Directory.CreateDirectory(Path.Combine(server.ClaudeHomePath, "file-history", externalId));
        var todos = Directory.CreateDirectory(Path.Combine(server.ClaudeHomePath, "todos"));
        var todo = Path.Combine(todos.FullName, $"{externalId}-agent-{externalId}.json");
        var otherTodo = Path.Combine(todos.FullName, "someone-else.json");
        await File.WriteAllTextAsync(todo, "[]", Token);
        await File.WriteAllTextAsync(otherTodo, "[]", Token);
        await ImportClaudeAsync(server, externalId);

        await LaneDeletionApi.DeleteAsync(server.Client, registered.Id, MainLane, new DeleteLaneRequest(false, true, false), Token);

        Directory.Exists(history.FullName).Should().BeFalse();
        File.Exists(todo).Should().BeFalse();
        File.Exists(otherTodo).Should().BeTrue();
    }

    [Fact]
    public async Task DeletedRun_Should_StayDeleted_When_ScannedImportedOrListedAgain()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        await HostApi.SetDiscoveryAsync(server.Client, true, Token);
        var externalId = await WriteFinishedClaudeLogAsync(server, repository.Path, "Gone for good", TimeSpan.FromHours(1));
        await AgentApi.WaitForSessionAsync(server.Client, session => session.ExternalSessionId == externalId, Token);

        await LaneDeletionApi.DeleteAsync(server.Client, registered.Id, MainLane, ChatOnly, Token);
        await File.WriteAllTextAsync(
            ClaudeLog(server, repository.Path, externalId),
            ObservedLogs.ClaudeUser(externalId, repository.Path, "Written again"),
            Token);
        await server.ScanObservedSessionsAsync(Token);
        var imported = await HostApi.ImportSessionsAsync(server.Client, [new SessionImportKeyContract(AgentVendorContract.ClaudeCode, externalId)], Token);
        var scan = await HostApi.ScanSessionsAsync(server.Client, Token);
        using var details = await server.Client.GetAsync(
            $"{ApiRoutes.SessionImports.Collection}/{AgentVendorContract.ClaudeCode}/{externalId}",
            Token);

        (await AgentApi.ListSessionsAsync(server.Client, Token)).Should().BeEmpty();
        imported.Imported.Should().BeEmpty();
        imported.Skipped.Should().ContainSingle().Which.Reason.Should().Be(SessionImportSkipReasonContract.Deleted);
        scan.Folders.SelectMany(folder => folder.Sessions).Should().NotContain(candidate => candidate.ExternalSessionId == externalId);
        details.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task DeleteLane_Should_PublishAgentDeleted()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var externalId = await WriteFinishedClaudeLogAsync(server, repository.Path, "Announce", TimeSpan.FromHours(1));
        var session = await ImportClaudeAsync(server, externalId);
        using var stream = await server.Client.GetAsync(ApiRoutes.Events.Stream, HttpCompletionOption.ResponseHeadersRead, Token);
        using var reader = new ServerSentEventReader(await stream.Content.ReadAsStreamAsync(Token));
        await reader.ReadUntilAsync(serverEvent => serverEvent.Type == ServerEventTypes.Ready, WaitTimeout, Token);

        await LaneDeletionApi.DeleteAsync(server.Client, registered.Id, MainLane, ChatOnly, Token);
        var deleted = await reader.ReadUntilAsync(serverEvent => serverEvent.Type == ServerEventTypes.AgentDeleted, WaitTimeout, Token);

        JsonSerializer.Deserialize(deleted.Data, LaneforgeJsonContext.Default.AgentDeletedContract)!.Id.Should().Be(session);
    }

    [Fact]
    public async Task DeleteLane_Should_RemoveWorktreeAndBranch_When_Asked()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var lane = await LaneDeletionApi.CreateLaneAsync(server.Client, registered.Id, "doomed", Token);
        var externalId = await WriteFinishedClaudeLogAsync(server, lane.WorktreePath!, "Lane work", TimeSpan.FromHours(1));
        var session = await ImportClaudeAsync(server, externalId);
        var mainLog = await WriteFinishedClaudeLogAsync(server, repository.Path, "Main work", TimeSpan.FromHours(1));
        var mainSession = await ImportClaudeAsync(server, mainLog);

        var preview = await LaneDeletionApi.PreviewAsync(server.Client, registered.Id, lane.Id, Token);
        var result = await LaneDeletionApi.DeleteAsync(server.Client, registered.Id, lane.Id, new DeleteLaneRequest(true, false, false), Token);

        preview.Runs.Select(run => run.Id).Should().Equal(session);
        preview.WorktreePath.Should().Be(lane.WorktreePath);
        preview.Branch.Should().Be("lf/doomed");
        preview.CanRemoveWorktree.Should().BeTrue();
        result.WorktreeRemoved.Should().BeTrue();
        Directory.Exists(lane.WorktreePath).Should().BeFalse();
        repository.Git(repository.Path, "branch", "--list", "lf/doomed").Trim().Should().BeEmpty();
        (await AgentApi.ListSessionsAsync(server.Client, Token)).Select(remaining => remaining.Id).Should().Equal(mainSession);
    }

    [Fact]
    public async Task DeleteMainLane_Should_Refuse_When_WorktreeRemovalIsAsked()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);

        using var response = await LaneDeletionApi.PostDeleteAsync(server.Client, registered.Id, MainLane, new DeleteLaneRequest(true, false, false), Token);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await ProblemResponse.ReadAsync(response, Token)).ErrorCode.Should().Be(ErrorCodes.LaneDeletionMainWorktree);
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public async Task DeleteLane_Should_KeepEverything_When_TranscriptCannotBeDeleted()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Read-only folders do not block deletion on Windows.");
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var externalId = await WriteFinishedClaudeLogAsync(server, repository.Path, "Locked", TimeSpan.FromHours(1));
        var session = await ImportClaudeAsync(server, externalId);
        var folder = Path.GetDirectoryName(ClaudeLog(server, repository.Path, externalId))!;
        File.SetUnixFileMode(folder, UnixFileMode.UserRead | UnixFileMode.UserExecute);
        try
        {
            using var response = await LaneDeletionApi.PostDeleteAsync(server.Client, registered.Id, MainLane, ChatOnly, Token);

            response.StatusCode.Should().Be(HttpStatusCode.Conflict);
            (await ProblemResponse.ReadAsync(response, Token)).ErrorCode.Should().Be(ErrorCodes.LaneDeletionTranscriptNotDeleted);
            var kept = await AgentApi.GetSessionAsync(server.Client, session, Token);
            kept.DeletionPending.Should().BeFalse();
            (await LaneDeletionApi.PreviewAsync(server.Client, registered.Id, MainLane, Token)).Pending.Should().BeFalse();
        }
        finally
        {
            File.SetUnixFileMode(folder, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
    }

    [Fact]
    public async Task DeleteLane_Should_DeleteCodexThreadThroughCodex()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var threadId = Guid.NewGuid().ToString();
        var rollout = ObservedLogs.CodexRolloutPath(server.CodexSessionsPath, threadId);
        await ObservedLogs.WriteOldLogAsync(
            rollout,
            ObservedLogs.CodexMeta(threadId, repository.Path)
            + ObservedLogs.CodexMessage("user", "Codex work")
            + ObservedLogs.CodexMessage("assistant", "Done")
            + ObservedLogs.CodexTaskComplete(),
            TimeSpan.FromHours(1),
            Token);
        await HostApi.ImportSessionsAsync(server.Client, [new SessionImportKeyContract(AgentVendorContract.Codex, threadId)], Token);

        await LaneDeletionApi.DeleteAsync(server.Client, registered.Id, MainLane, ChatOnly, Token);

        File.Exists(rollout).Should().BeFalse();
        (await File.ReadAllTextAsync(Path.Combine(server.CodexHomePath, "deleted-threads.log"), Token)).Should().Contain(threadId);
        (await AgentApi.ListSessionsAsync(server.Client, Token)).Should().BeEmpty();
    }

    [Fact]
    public async Task DeleteLane_Should_Refuse_When_CodexStillHasTheThreadOpen()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        const string threadId = "active-writer-thread";
        var rollout = ObservedLogs.CodexRolloutPath(server.CodexSessionsPath, threadId);
        await ObservedLogs.WriteOldLogAsync(
            rollout,
            ObservedLogs.CodexMeta(threadId, repository.Path) + ObservedLogs.CodexMessage("user", "Open elsewhere") + ObservedLogs.CodexMessage("assistant", "Done"),
            TimeSpan.FromHours(1),
            Token);
        await HostApi.ImportSessionsAsync(server.Client, [new SessionImportKeyContract(AgentVendorContract.Codex, threadId)], Token);

        using var response = await LaneDeletionApi.PostDeleteAsync(server.Client, registered.Id, MainLane, ChatOnly, Token);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        File.Exists(rollout).Should().BeTrue();
        (await AgentApi.ListSessionsAsync(server.Client, Token)).Should().ContainSingle();
    }

    [Fact]
    public async Task DeleteLane_Should_Refuse_When_AgentRunsAndWhenFinishedIsNotSet()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var started = await StartSlowAsync(server, registered.Id, "busy");

        using var response = await LaneDeletionApi.PostDeleteAsync(server.Client, registered.Id, LaneId("busy"), ChatOnly, Token);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await ProblemResponse.ReadAsync(response, Token)).ErrorCode.Should().Be(ErrorCodes.LaneDeletionAgentRunning);
        (await AgentApi.GetSessionAsync(server.Client, started.Id, Token)).DeletionPending.Should().BeFalse();
        await AgentApi.InterruptAsync(server.Client, started.Id, Token);
    }

    [Fact]
    public async Task DeleteWhenFinished_Should_DeleteManagedRun_When_TurnEnds()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var started = await StartSlowAsync(server, registered.Id, "turn-end");

        var result = await LaneDeletionApi.DeleteAsync(server.Client, registered.Id, LaneId("turn-end"), new DeleteLaneRequest(true, false, true), Token);
        var marked = await AgentApi.GetSessionAsync(server.Client, started.Id, Token);
        await AgentApi.InterruptAsync(server.Client, started.Id, Token);
        await LaneDeletionApi.WaitUntilGoneAsync(server.Client, started.Id, Token);

        result.PendingRuns.Should().Be(1);
        marked.DeletionPending.Should().BeTrue();
        await Eventually.WaitForAsync(
            () => Task.FromResult(Directory.Exists(started.Cwd) || repository.Git(repository.Path, "branch", "--list", "lf/turn-end").Trim().Length > 0),
            remains => !remains,
            _ => "The lane worktree or branch was not removed.",
            WaitTimeout,
            TimeSpan.FromMilliseconds(100),
            Token);
    }

    [Fact]
    public async Task DeleteWhenFinished_Should_CancelInputAndDelete_When_AgentWaitsForInput()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var asking = await AgentApi.StartAsync(server.Client, registered.Id, "asking", "ASK:ls", Token);
        var pending = await PendingInputApi.WaitForAsync(server.Client, asking.Id, PendingInputKindContract.Approval, Token);

        await LaneDeletionApi.DeleteAsync(server.Client, registered.Id, LaneId("asking"), new DeleteLaneRequest(false, false, true), Token);
        await LaneDeletionApi.WaitUntilGoneAsync(server.Client, asking.Id, Token);

        (await PendingInputApi.ListAsync(server.Client, Token)).Should().NotContain(input => input.Id == pending.Id);
    }

    [Fact]
    public async Task DeleteWhenFinished_Should_KeepRun_When_Cancelled()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var started = await StartSlowAsync(server, registered.Id, "kept");
        await LaneDeletionApi.DeleteAsync(server.Client, registered.Id, LaneId("kept"), new DeleteLaneRequest(true, false, true), Token);

        using var cancelled = await LaneDeletionApi.CancelAsync(server.Client, registered.Id, LaneId("kept"), Token);
        await AgentApi.InterruptAsync(server.Client, started.Id, Token);
        await AgentApi.WaitForEventsAsync(server.Client, started.Id, events => events.Any(agentEvent => agentEvent.Kind == AgentEventKindContract.Status), Token);
        using var again = await LaneDeletionApi.CancelAsync(server.Client, registered.Id, LaneId("kept"), Token);

        cancelled.StatusCode.Should().Be(HttpStatusCode.NoContent);
        again.StatusCode.Should().Be(HttpStatusCode.NotFound);
        var kept = await AgentApi.GetSessionAsync(server.Client, started.Id, Token);
        kept.DeletionPending.Should().BeFalse();
        Directory.Exists(started.Cwd).Should().BeTrue();
    }

    [Fact]
    public async Task DeleteWhenFinished_Should_RunAfterRestart_When_RequestWasPending()
    {
        using var repository = GitTestRepository.Create();
        var databaseFolder = Path.Combine(Path.GetTempPath(), "laneforge-tests", Guid.NewGuid().ToString("N"));
        Dictionary<string, string?> settings = new(StringComparer.Ordinal)
        {
            ["StoreOptions:DatabasePath"] = Path.Combine(databaseFolder, "laneforge.db"),
            ["LaneDeletionOptions:CheckInterval"] = "01:00:00"
        };
        try
        {
            AgentSessionContract started;
            await using (var first = await HostTestServer.StartAsync(settings, Token))
            {
                var registered = await HostApi.RegisterAsync(first.Client, repository.Path, Token);
                started = await StartSlowAsync(first, registered.Id, "restart");
                await LaneDeletionApi.DeleteAsync(first.Client, registered.Id, LaneId("restart"), new DeleteLaneRequest(false, false, true), Token);
            }

            await using var second = await HostTestServer.StartAsync(settings, Token);
            await LaneDeletionApi.WaitUntilGoneAsync(second.Client, started.Id, Token);
        }
        finally
        {
            if (Directory.Exists(databaseFolder))
            {
                Directory.Delete(databaseFolder, recursive: true);
            }
        }
    }

    [Fact]
    public async Task DeleteWhenFinished_Should_WaitForQuietWindow_When_ImportedRunIsActive()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(
            new Dictionary<string, string?>(StringComparer.Ordinal)
            {
                ["LaneDeletionOptions:CheckInterval"] = "00:00:00.100",
                ["LaneDeletionOptions:QuietWindow"] = "00:00:01.500"
            },
            Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var finished = await WriteFinishedClaudeLogAsync(server, repository.Path, "Finished just now", TimeSpan.Zero);
        var finishedSession = await ImportClaudeAsync(server, finished);
        var unfinished = Guid.NewGuid().ToString();
        await ObservedLogs.WriteOldLogAsync(
            ClaudeLog(server, repository.Path, unfinished),
            ObservedLogs.ClaudeUser(unfinished, repository.Path, "Still thinking")
            + ObservedLogs.ClaudeAssistant(unfinished, repository.Path, "Working on it"),
            TimeSpan.FromHours(1),
            Token);
        var unfinishedSession = await ImportClaudeAsync(server, unfinished);

        using var refused = await LaneDeletionApi.PostDeleteAsync(server.Client, registered.Id, MainLane, ChatOnly, Token);
        var result = await LaneDeletionApi.DeleteAsync(server.Client, registered.Id, MainLane, new DeleteLaneRequest(false, false, true), Token);
        await LaneDeletionApi.WaitUntilGoneAsync(server.Client, finishedSession, Token);
        await Task.Delay(TimeSpan.FromSeconds(2), Token);

        refused.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (result.DeletedRuns + result.PendingRuns).Should().Be(2);
        result.PendingRuns.Should().BeGreaterThanOrEqualTo(1);
        (await AgentApi.GetSessionAsync(server.Client, unfinishedSession, Token)).DeletionPending.Should().BeTrue();
        File.Exists(ClaudeLog(server, repository.Path, finished)).Should().BeFalse();
    }

    [Fact]
    public async Task DeletedCodexRun_Should_StayDeleted_When_ScannedOrImportedAgain()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        await HostApi.SetDiscoveryAsync(server.Client, true, Token);
        var threadId = Guid.NewGuid().ToString();
        var rollout = ObservedLogs.CodexRolloutPath(server.CodexSessionsPath, threadId);
        var content = ObservedLogs.CodexMeta(threadId, repository.Path)
                      + ObservedLogs.CodexMessage("user", "Codex gone")
                      + ObservedLogs.CodexMessage("assistant", "Done")
                      + ObservedLogs.CodexTaskComplete();
        await ObservedLogs.WriteOldLogAsync(rollout, content, TimeSpan.FromHours(1), Token);
        await AgentApi.WaitForSessionAsync(server.Client, session => session.ExternalSessionId == threadId, Token);

        await LaneDeletionApi.DeleteAsync(server.Client, registered.Id, MainLane, ChatOnly, Token);
        await ObservedLogs.WriteOldLogAsync(rollout, content, TimeSpan.FromHours(1), Token);
        await server.ScanObservedSessionsAsync(Token);
        var imported = await HostApi.ImportSessionsAsync(server.Client, [new SessionImportKeyContract(AgentVendorContract.Codex, threadId)], Token);
        var scan = await HostApi.ScanSessionsAsync(server.Client, Token);
        using var details = await server.Client.GetAsync(
            $"{ApiRoutes.SessionImports.Collection}/{AgentVendorContract.Codex}/{threadId}",
            Token);

        (await AgentApi.ListSessionsAsync(server.Client, Token)).Should().BeEmpty();
        imported.Imported.Should().BeEmpty();
        imported.Skipped.Should().ContainSingle().Which.Reason.Should().Be(SessionImportSkipReasonContract.Deleted);
        scan.Folders.SelectMany(folder => folder.Sessions).Should().NotContain(candidate => candidate.ExternalSessionId == threadId);
        details.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task DeleteWhenFinished_Should_WaitForQuietWindow_When_ImportedCodexRunIsActive()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(
            new Dictionary<string, string?>(StringComparer.Ordinal)
            {
                ["LaneDeletionOptions:CheckInterval"] = "00:00:00.100",
                ["LaneDeletionOptions:QuietWindow"] = "00:00:01.500"
            },
            Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var finished = Guid.NewGuid().ToString();
        var finishedRollout = ObservedLogs.CodexRolloutPath(server.CodexSessionsPath, finished);
        await ObservedLogs.WriteOldLogAsync(
            finishedRollout,
            ObservedLogs.CodexMeta(finished, repository.Path) + ObservedLogs.CodexMessage("user", "Finished just now") + ObservedLogs.CodexMessage("assistant", "Done") + ObservedLogs.CodexTaskComplete(),
            TimeSpan.Zero,
            Token);
        var finishedSession = await ImportCodexAsync(server, finished);
        var unfinished = Guid.NewGuid().ToString();
        var unfinishedRollout = ObservedLogs.CodexRolloutPath(server.CodexSessionsPath, unfinished);
        await ObservedLogs.WriteOldLogAsync(
            unfinishedRollout,
            ObservedLogs.CodexMeta(unfinished, repository.Path)
            + ObservedLogs.CodexMessage("user", "Still thinking")
            + ObservedLogs.CodexMessage("assistant", "Working on it"),
            TimeSpan.FromHours(1),
            Token);
        var unfinishedSession = await ImportCodexAsync(server, unfinished);

        using var refused = await LaneDeletionApi.PostDeleteAsync(server.Client, registered.Id, MainLane, ChatOnly, Token);
        var result = await LaneDeletionApi.DeleteAsync(server.Client, registered.Id, MainLane, new DeleteLaneRequest(false, false, true), Token);
        await LaneDeletionApi.WaitUntilGoneAsync(server.Client, finishedSession, Token);
        await Task.Delay(TimeSpan.FromSeconds(2), Token);

        refused.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (result.DeletedRuns + result.PendingRuns).Should().Be(2);
        result.PendingRuns.Should().BeGreaterThanOrEqualTo(1);
        (await AgentApi.GetSessionAsync(server.Client, unfinishedSession, Token)).DeletionPending.Should().BeTrue();
        File.Exists(finishedRollout).Should().BeFalse();
        File.Exists(unfinishedRollout).Should().BeTrue();
    }

    [Fact]
    public async Task DeleteLane_Should_FindCodexRolloutsByThreadId_When_TheyAreNotTracked()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var threadId = Guid.NewGuid().ToString();
        var rollout = ObservedLogs.CodexRolloutPath(server.CodexSessionsPath, threadId);
        await ObservedLogs.WriteOldLogAsync(
            rollout,
            ObservedLogs.CodexMeta(threadId, repository.Path)
            + ObservedLogs.CodexMessage("user", "Archived too")
            + ObservedLogs.CodexMessage("assistant", "Done")
            + ObservedLogs.CodexTaskComplete(),
            TimeSpan.FromHours(1),
            Token);
        await HostApi.ImportSessionsAsync(server.Client, [new SessionImportKeyContract(AgentVendorContract.Codex, threadId)], Token);
        var archived = Path.Combine(server.CodexHomePath, "archived_sessions", Path.GetFileName(rollout));
        Directory.CreateDirectory(Path.GetDirectoryName(archived)!);
        await ObservedLogs.WriteOldLogAsync(archived, "{}\n", TimeSpan.FromHours(1), Token);
        var snapshot = Path.Combine(server.CodexHomePath, "shell_snapshots", $"{threadId}.sh");
        Directory.CreateDirectory(Path.GetDirectoryName(snapshot)!);
        await File.WriteAllTextAsync(snapshot, "", Token);

        var preview = await LaneDeletionApi.PreviewAsync(server.Client, registered.Id, MainLane, Token);
        await LaneDeletionApi.DeleteAsync(server.Client, registered.Id, MainLane, new DeleteLaneRequest(false, true, false), Token);

        var run = preview.Runs.Should().ContainSingle().Subject;
        run.Transcripts.Should().BeEquivalentTo([rollout, archived]);
        run.AgentFiles.Should().Equal(snapshot);
        File.Exists(rollout).Should().BeFalse();
        File.Exists(archived).Should().BeFalse();
        File.Exists(snapshot).Should().BeFalse();
    }

    [Fact]
    public async Task DeleteWhenFinished_Should_DeleteManagedCodexRun_When_TurnEnds()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var started = await AgentApi.StartAsync(server.Client, registered.Id, "codex-turn", "SLOW", Token, AgentVendorContract.Codex);
        await AgentApi.WaitForEventsAsync(server.Client, started.Id, events => events.Any(agentEvent => agentEvent.Text == "working"), Token);

        using var refused = await LaneDeletionApi.PostDeleteAsync(server.Client, registered.Id, LaneId("codex-turn"), ChatOnly, Token);
        var result = await LaneDeletionApi.DeleteAsync(server.Client, registered.Id, LaneId("codex-turn"), new DeleteLaneRequest(true, false, true), Token);
        await AgentApi.InterruptAsync(server.Client, started.Id, Token);
        await LaneDeletionApi.WaitUntilGoneAsync(server.Client, started.Id, Token);

        refused.StatusCode.Should().Be(HttpStatusCode.Conflict);
        result.PendingRuns.Should().Be(1);
        await Eventually.WaitForAsync(
            () => Task.FromResult(Directory.Exists(started.Cwd)),
            exists => !exists,
            _ => "The lane worktree was not removed.",
            WaitTimeout,
            TimeSpan.FromMilliseconds(100),
            Token);
    }

    [Fact]
    public async Task DeleteWhenFinished_Should_CancelCodexApprovalAndDelete_When_CodexWaitsForInput()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var asking = await AgentApi.StartAsync(server.Client, registered.Id, "codex-asking", "APPROVE", Token, AgentVendorContract.Codex);
        var pending = await PendingInputApi.WaitForAsync(server.Client, asking.Id, PendingInputKindContract.Approval, Token);

        await LaneDeletionApi.DeleteAsync(server.Client, registered.Id, LaneId("codex-asking"), new DeleteLaneRequest(false, false, true), Token);
        await LaneDeletionApi.WaitUntilGoneAsync(server.Client, asking.Id, Token);

        (await PendingInputApi.ListAsync(server.Client, Token)).Should().NotContain(input => input.Id == pending.Id);
    }

    [Fact]
    public async Task DeleteLane_Should_KeepItsSpendInCosts()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var started = await AgentApi.StartAsync(server.Client, registered.Id, "paid", "hello", Token);
        await AgentApi.WaitForEventsAsync(server.Client, started.Id, list => AgentApi.IdleCount(list) == 1, Token);
        var before = await GetCostsAsync(server);

        await LaneDeletionApi.DeleteAsync(server.Client, registered.Id, LaneId("paid"), new DeleteLaneRequest(true, false, false), Token);
        var after = await GetCostsAsync(server);

        before.TotalUsd.Should().BeGreaterThan(0);
        after.TotalUsd.Should().BeApproximately(before.TotalUsd, 1e-9);
        after.Repositories.Should().ContainSingle().Which.CostUsd.Should().BeApproximately(before.TotalUsd, 1e-9);
        var row = after.Sessions.Should().ContainSingle().Subject;
        row.AgentId.Should().Be(started.Id);
        row.Deleted.Should().BeTrue();
        before.Sessions.Should().ContainSingle().Which.Deleted.Should().BeFalse();
        (await AgentApi.ListSessionsAsync(server.Client, Token)).Should().BeEmpty();
    }

    private static async Task<Contracts.Features.Costs.Models.CostSummaryContract> GetCostsAsync(HostTestServer server) =>
        (await server.Client.GetFromJsonAsync(
            $"{ApiRoutes.Costs.Summary}?tzOffset=0",
            LaneforgeJsonContext.Default.CostSummaryContract,
            Token))!;

    private static string LaneId(string name) => $"branch:lf/{name}";

    private static async Task<AgentSessionContract> StartSlowAsync(HostTestServer server, Guid repositoryId, string laneName)
    {
        var started = await AgentApi.StartAsync(server.Client, repositoryId, laneName, "SLOW", Token);
        await AgentApi.WaitForEventsAsync(server.Client, started.Id, events => events.Any(agentEvent => agentEvent.Text == "working"), Token);
        return started;
    }

    private static string AttachmentRoot(HostTestServer server) =>
        Path.Combine(Path.GetDirectoryName(server.ClaudeHomePath)!, "attachments");

    private static string ClaudeLog(HostTestServer server, string cwd, string externalId) =>
        ObservedLogs.ClaudeLogPath(server.ClaudeProjectsPath, cwd, externalId);

    private static async Task<Guid> ImportClaudeAsync(HostTestServer server, string externalId)
    {
        var imported = await HostApi.ImportSessionsAsync(server.Client, [new SessionImportKeyContract(AgentVendorContract.ClaudeCode, externalId)], Token);
        return imported.Imported.Should().ContainSingle().Subject.Id;
    }

    private static async Task<Guid> ImportCodexAsync(HostTestServer server, string threadId)
    {
        var imported = await HostApi.ImportSessionsAsync(server.Client, [new SessionImportKeyContract(AgentVendorContract.Codex, threadId)], Token);
        return imported.Imported.Should().ContainSingle().Subject.Id;
    }

    private static async Task<string> WriteFinishedClaudeLogAsync(HostTestServer server, string cwd, string prompt, TimeSpan age)
    {
        var externalId = Guid.NewGuid().ToString();
        await ObservedLogs.WriteOldLogAsync(
            ClaudeLog(server, cwd, externalId),
            ObservedLogs.ClaudeUser(externalId, cwd, prompt) + ObservedLogs.ClaudeFinalAssistant(externalId, cwd, "Done"),
            age,
            Token);
        return externalId;
    }
}
