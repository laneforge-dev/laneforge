using Laneforge.Contracts.Features.LaneGit.Endpoints.OpenLaneInEditor;
using Laneforge.Contracts.Features.LaneGit.Models;
using Laneforge.Contracts.Features.Settings.Endpoints.UpdateSettings;
using Laneforge.Core.Abstraction.Store;
using Laneforge.Core.Store.Models;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Host.IntegrationTests.Tests.LaneGit;

public sealed class LaneGitEndpointsTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Status_Should_ListUncommittedFilesAndDivergence()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var lane = await LaneGitApi.CreateLaneAsync(server.Client, registered.Id, "status", Token);
        repository.WriteFile("main.txt", "main\n");
        repository.CommitAll("Main work");
        repository.WriteFile("src/App.cs", "class Changed {}\n", lane.WorktreePath);

        var status = await LaneGitApi.StatusAsync(server.Client, registered.Id, lane.Id, Token);

        status.Branch.Should().Be("lf/status");
        status.BaseBranch.Should().Be("main");
        status.BehindBase.Should().Be(1);
        status.AheadOfBase.Should().Be(0);
        status.HasRemote.Should().BeFalse();
        status.Operation.Should().Be(LaneGitOperationContract.None);
        status.AgentRunning.Should().BeFalse();
        status.UncommittedFiles.Should().Equal(new LaneGitFileContract("src/App.cs", FileChangeKindContract.Modified));
        status.LocalMergeBlocker.Should().Contain("behind");
    }

    [Fact]
    public async Task Status_Should_RefuseTheMainCheckout()
    {
        using var repository = GitTestRepository.Create();
        repository.WriteFile("README.md", "dirty main checkout");
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);

        using var response = await server.Client.GetAsync(
            HostApi.Route(ApiRoutes.Repositories.LaneGit, registered.Id, "branch:main"),
            Token);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await ProblemResponse.ReadAsync(response, Token)).ErrorCode.Should().Be(ErrorCodes.LaneGitUnavailable);
    }

    [Fact]
    public async Task Commit_Then_MergeLocally_Should_LandTheLaneOnBase()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var lane = await LaneGitApi.CreateLaneAsync(server.Client, registered.Id, "ship", Token);
        repository.WriteFile("feature.txt", "feature\n", lane.WorktreePath);

        using var commit = await LaneGitApi.CommitAsync(server.Client, registered.Id, lane.Id, "Add feature", ["feature.txt"], Token);
        (await LaneGitApi.ResultAsync(commit, Token)).Outcome.Should().Be(LaneGitOutcomeContract.Succeeded);
        var committed = await LaneGitApi.StatusAsync(server.Client, registered.Id, lane.Id, Token);
        committed.UncommittedFiles.Should().BeEmpty();
        committed.AheadOfBase.Should().Be(1);
        committed.LocalMergeBlocker.Should().BeNull();

        using var merge = await LaneGitApi.PostAsync(server.Client, ApiRoutes.Repositories.LaneGitMergeLocally, registered.Id, lane.Id, Token);

        (await LaneGitApi.ResultAsync(merge, Token)).Outcome.Should().Be(LaneGitOutcomeContract.Succeeded);
        File.ReadAllText(Path.Combine(repository.Path, "feature.txt")).Should().Be("feature\n");
        repository.Git(null, "log", "-1", "--format=%s").Trim().Should().Be("Merge branch 'lf/ship'");
    }

    [Fact]
    public async Task Commit_Should_ReturnHookOutput_When_HookFails()
    {
        using var repository = GitTestRepository.Create();
        repository.WriteHook("commit-msg", "#!/bin/sh\necho 'message must reference an issue' >&2\nexit 1\n");
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var lane = await LaneGitApi.CreateLaneAsync(server.Client, registered.Id, "hook", Token);
        repository.WriteFile("feature.txt", "feature\n", lane.WorktreePath);

        using var commit = await LaneGitApi.CommitAsync(server.Client, registered.Id, lane.Id, "Add feature", ["feature.txt"], Token);

        var result = await LaneGitApi.ResultAsync(commit, Token);
        result.Outcome.Should().Be(LaneGitOutcomeContract.Failed);
        result.Output.Should().Contain("message must reference an issue");
        (await LaneGitApi.StatusAsync(server.Client, registered.Id, lane.Id, Token)).AheadOfBase.Should().Be(0);
    }

    [Fact]
    public async Task UpdateFromBase_Should_AbortOnConflict_OrKeepItForTheEditor()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var lane = await LaneGitApi.CreateLaneAsync(server.Client, registered.Id, "conflict", Token);
        repository.WriteFile("src/App.cs", "class Lane {}\n", lane.WorktreePath);
        repository.CommitAll("Lane work", lane.WorktreePath);
        repository.WriteFile("src/App.cs", "class Main {}\n");
        repository.CommitAll("Main work");
        var mainHead = repository.Git(null, "rev-parse", "HEAD").Trim();

        using var aborted = await LaneGitApi.SyncAsync(server.Client, ApiRoutes.Repositories.LaneGitUpdate, registered.Id, lane.Id, false, Token);
        var abortedResult = await LaneGitApi.ResultAsync(aborted, Token);
        abortedResult.Outcome.Should().Be(LaneGitOutcomeContract.Conflict);
        abortedResult.ConflictedFiles.Should().Equal("src/App.cs");
        abortedResult.ConflictsKept.Should().BeFalse();
        (await LaneGitApi.StatusAsync(server.Client, registered.Id, lane.Id, Token)).Operation.Should().Be(LaneGitOperationContract.None);

        using var kept = await LaneGitApi.SyncAsync(server.Client, ApiRoutes.Repositories.LaneGitUpdate, registered.Id, lane.Id, true, Token);
        (await LaneGitApi.ResultAsync(kept, Token)).ConflictsKept.Should().BeTrue();
        var inProgress = await LaneGitApi.StatusAsync(server.Client, registered.Id, lane.Id, Token);
        inProgress.Operation.Should().Be(LaneGitOperationContract.Merge);
        inProgress.ConflictMarkersRemain.Should().BeTrue();

        using var blocked = await LaneGitApi.PostAsync(server.Client, ApiRoutes.Repositories.LaneGitPush, registered.Id, lane.Id, Token);
        blocked.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await ProblemResponse.ReadAsync(blocked, Token)).ErrorCode.Should().Be(ErrorCodes.LaneGitMergeInProgress);

        repository.WriteFile("src/App.cs", "class Both {}\n", lane.WorktreePath);
        using var finished = await LaneGitApi.PostAsync(server.Client, ApiRoutes.Repositories.LaneGitMergeContinue, registered.Id, lane.Id, Token);
        (await LaneGitApi.ResultAsync(finished, Token)).Outcome.Should().Be(LaneGitOutcomeContract.Succeeded);
        var done = await LaneGitApi.StatusAsync(server.Client, registered.Id, lane.Id, Token);
        done.Operation.Should().Be(LaneGitOperationContract.None);
        done.BehindBase.Should().Be(0);
        repository.Git(null, "rev-parse", "HEAD").Trim().Should().Be(mainHead);
        repository.Git(null, "status", "--porcelain").Should().BeEmpty();
    }

    [Fact]
    public async Task AbortMerge_Should_ReturnTheLaneToItsCommit()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var lane = await LaneGitApi.CreateLaneAsync(server.Client, registered.Id, "abort", Token);
        repository.WriteFile("src/App.cs", "class Lane {}\n", lane.WorktreePath);
        repository.CommitAll("Lane work", lane.WorktreePath);
        repository.WriteFile("src/App.cs", "class Main {}\n");
        repository.CommitAll("Main work");
        using (await LaneGitApi.SyncAsync(server.Client, ApiRoutes.Repositories.LaneGitUpdate, registered.Id, lane.Id, true, Token))
        {
        }

        using var abort = await LaneGitApi.PostAsync(server.Client, ApiRoutes.Repositories.LaneGitMergeAbort, registered.Id, lane.Id, Token);

        (await LaneGitApi.ResultAsync(abort, Token)).Outcome.Should().Be(LaneGitOutcomeContract.Succeeded);
        File.ReadAllText(Path.Combine(lane.WorktreePath!, "src", "App.cs")).Should().Be("class Lane {}\n");
    }

    [Fact]
    public async Task Push_Then_Pull_Should_TrackOrigin()
    {
        using var repository = GitTestRepository.Create();
        repository.AddOrigin();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var lane = await LaneGitApi.CreateLaneAsync(server.Client, registered.Id, "remote", Token);
        repository.WriteFile("lane.txt", "lane\n", lane.WorktreePath);
        repository.CommitAll("Lane work", lane.WorktreePath);

        using var push = await LaneGitApi.PostAsync(server.Client, ApiRoutes.Repositories.LaneGitPush, registered.Id, lane.Id, Token);
        (await LaneGitApi.ResultAsync(push, Token)).Outcome.Should().Be(LaneGitOutcomeContract.Succeeded);

        var other = repository.Clone("other");
        repository.Git(other, "checkout", "--quiet", "lf/remote");
        repository.WriteFile("remote.txt", "remote\n", other);
        repository.CommitAll("Remote work", other);
        repository.Git(other, "push", "--quiet", "origin", "lf/remote");

        using var pull = await LaneGitApi.SyncAsync(server.Client, ApiRoutes.Repositories.LaneGitPull, registered.Id, lane.Id, false, Token);

        (await LaneGitApi.ResultAsync(pull, Token)).Outcome.Should().Be(LaneGitOutcomeContract.Succeeded);
        File.Exists(Path.Combine(lane.WorktreePath!, "remote.txt")).Should().BeTrue();
        var status = await LaneGitApi.StatusAsync(server.Client, registered.Id, lane.Id, Token);
        status.Upstream.Should().Be("origin/lf/remote");
        status.HasRemote.Should().BeTrue();
        status.BehindUpstream.Should().Be(0);
    }

    [Fact]
    public async Task GitActions_Should_BeRefused_While_AnAgentRunsInTheLane()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var lane = await LaneGitApi.CreateLaneAsync(server.Client, registered.Id, "busy", Token);
        repository.WriteFile("feature.txt", "feature\n", lane.WorktreePath);
        await server.InScopeAsync(async services =>
        {
            var database = services.GetRequiredService<ILaneforgeDatabase>();
            var now = DateTimeOffset.UtcNow;
            database.AgentSessions.Add(new AgentSession(
                Guid.NewGuid(),
                AgentSessionKind.Observed,
                AgentVendor.ClaudeCode,
                registered.Id,
                null,
                "external",
                lane.WorktreePath!,
                null,
                AgentSessionStatus.Running,
                "Working",
                null,
                now,
                now));
            await database.SaveChangesAsync(Token);
        });

        var status = await LaneGitApi.StatusAsync(server.Client, registered.Id, lane.Id, Token);
        using var commit = await LaneGitApi.CommitAsync(server.Client, registered.Id, lane.Id, "Add feature", ["feature.txt"], Token);

        status.AgentRunning.Should().BeTrue();
        commit.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await ProblemResponse.ReadAsync(commit, Token)).ErrorCode.Should().Be(ErrorCodes.LaneGitAgentRunning);
    }

    [Fact]
    public async Task OpenInEditor_Should_RunTheConfiguredCustomCommand()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var lane = await LaneGitApi.CreateLaneAsync(server.Client, registered.Id, "editor", Token);
        var marker = Path.Combine(repository.RootPath, "opened.txt");
        using (var settings = await server.Client.PutAsJsonAsync(
                   ApiRoutes.Settings.Root,
                   new UpdateSettingsRequest("acceptEdits", null, null, Editor: $"\"{FakeAgentExecutables.Editor}\" \"{marker}\" {{path}}"),
                   LaneforgeJsonContext.Default.UpdateSettingsRequest,
                   Token))
        {
            settings.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        using var response = await server.Client.PostAsJsonAsync(
            HostApi.Route(ApiRoutes.Repositories.LaneOpenInEditor, registered.Id, lane.Id),
            new OpenLaneInEditorRequest("src/App.cs"),
            LaneforgeJsonContext.Default.OpenLaneInEditorRequest,
            Token);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var opened = await Eventually.UntilAsync(
            () => Task.FromResult(File.Exists(marker) ? File.ReadAllText(marker) : string.Empty),
            text => text.Length > 0,
            TimeSpan.FromSeconds(10),
            TimeSpan.FromMilliseconds(50),
            Token);
        opened.Trim().Should().Be(Path.Combine(lane.WorktreePath!, "src", "App.cs"));
    }
}
