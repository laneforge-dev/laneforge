using Laneforge.Core.Abstraction.Store;
using Laneforge.Host.Features.Settings.Extensions;
using Microsoft.Extensions.DependencyInjection;
using Laneforge.Core.Store.Models;
using Laneforge.Contracts.Features.SessionImports.Models;
using Laneforge.Host.Features.Agents.Services;
using Laneforge.Contracts.Features.SessionImports.Endpoints.GetSessionImportDetails;
using System.Net;

namespace Laneforge.Host.IntegrationTests.Tests.SessionImports;

public sealed class SessionImportsEndpointsTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ObservedSession_Should_NotAppear_When_DiscoveryIsOff()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        await WriteClaudeLogAsync(server, repository.Path, "Terminal work");

        await server.ScanObservedSessionsAsync(Token);

        (await AgentApi.ListSessionsAsync(server.Client, Token)).Should().BeEmpty();
    }

    [Fact]
    public async Task ObservedSession_Should_AppearOnlyInRegisteredRepositories_When_DiscoveryIsOn()
    {
        using var repository = GitTestRepository.Create();
        using var unregistered = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var outside = await WriteClaudeLogAsync(server, unregistered.Path, "Elsewhere");
        await server.ScanObservedSessionsAsync(Token);

        await HostApi.SetDiscoveryAsync(server.Client, true, Token);
        var inside = await WriteClaudeLogAsync(server, repository.Path, "Inside");
        var session = await AgentApi.WaitForSessionAsync(server.Client, candidate => candidate.ExternalSessionId == inside, Token);
        await server.ScanObservedSessionsAsync(Token);

        session.RepositoryId.Should().Be(registered.Id);
        (await AgentApi.ListSessionsAsync(server.Client, Token)).Should().ContainSingle()
            .Which.ExternalSessionId.Should().NotBe(outside);
    }

    [Fact]
    public async Task ScanSessions_Should_GroupCandidatesByFolderWithFolderState()
    {
        using var repository = GitTestRepository.Create();
        using var unregistered = GitTestRepository.Create();
        var plainFolder = Path.Combine(unregistered.RootPath, "plain");
        Directory.CreateDirectory(plainFolder);
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var inRepository = await WriteClaudeLogAsync(server, repository.Path, "Fix the parser");
        var inGit = await WriteCodexLogAsync(server, unregistered.Path, "Add tests");
        var inPlain = await WriteClaudeLogAsync(server, plainFolder, "Sketch ideas");
        var inMissing = await WriteClaudeLogAsync(server, Path.Combine(unregistered.RootPath, "gone"), "Lost");

        var scan = await HostApi.ScanSessionsAsync(server.Client, Token);

        var registeredFolder = scan.Folders.Should().ContainSingle(folder => folder.Path == repository.Path).Subject;
        registeredFolder.State.Should().Be(SessionImportFolderStateContract.Registered);
        registeredFolder.RepositoryId.Should().Be(registered.Id);
        var candidate = registeredFolder.Sessions.Should().ContainSingle().Subject;
        candidate.ExternalSessionId.Should().Be(inRepository);
        candidate.Vendor.Should().Be(AgentVendorContract.ClaudeCode);
        candidate.Title.Should().Be("Fix the parser");
        candidate.Imported.Should().BeFalse();
        candidate.SessionId.Should().BeNull();

        var gitFolder = scan.Folders.Should().ContainSingle(folder => folder.Path == unregistered.Path).Subject;
        gitFolder.State.Should().Be(SessionImportFolderStateContract.GitRepository);
        gitFolder.RepositoryPath.Should().Be(unregistered.Path);
        gitFolder.Sessions.Should().ContainSingle().Which.Should().Match<SessionImportCandidateContract>(
            session => session.ExternalSessionId == inGit && session.Vendor == AgentVendorContract.Codex);

        scan.Folders.Should().ContainSingle(folder => folder.Path == plainFolder)
            .Which.Should().Match<SessionImportFolderContract>(
                folder => folder.State == SessionImportFolderStateContract.NotGit && folder.Sessions[0].ExternalSessionId == inPlain);
        scan.Folders.Should().ContainSingle(folder => folder.Path.EndsWith("gone"))
            .Which.Should().Match<SessionImportFolderContract>(
                folder => folder.State == SessionImportFolderStateContract.Missing && folder.Sessions[0].ExternalSessionId == inMissing);
    }

    [Fact]
    public async Task ImportSessions_Should_AttachMainCheckoutSessionAndBeIdempotent()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var externalId = await WriteClaudeLogAsync(server, repository.Path, "Review main");

        var first = await HostApi.ImportSessionsAsync(server.Client, [Key(externalId)], Token);
        var again = await HostApi.ImportSessionsAsync(server.Client, [Key(externalId)], Token);
        var imported = first.Imported.Should().ContainSingle().Subject;
        var events = await AgentApi.GetEventsAsync(server.Client, imported.Id, Token);
        var scan = await HostApi.ScanSessionsAsync(server.Client, Token);

        first.Skipped.Should().BeEmpty();
        imported.Kind.Should().Be(AgentSessionKindContract.Observed);
        imported.RepositoryId.Should().Be(registered.Id);
        imported.LaneId.Should().BeNull();
        imported.Cwd.Should().Be(repository.Path);
        again.Imported.Should().ContainSingle().Which.Id.Should().Be(imported.Id);
        events.Select(agentEvent => agentEvent.Text).Should().Equal("Review main");
        (await AgentApi.ListSessionsAsync(server.Client, Token)).Should().ContainSingle().Which.Id.Should().Be(imported.Id);
        scan.Folders.Single().Sessions.Single().Should().Match<SessionImportCandidateContract>(
            candidate => candidate.Imported && candidate.SessionId == imported.Id);
    }

    public static TheoryData<AgentVendorContract> Vendors => new(AgentVendorContract.ClaudeCode, AgentVendorContract.Codex);

    [Theory]
    [MemberData(nameof(Vendors))]
    public async Task ImportSessions_Should_ShowFinishedReadRun_When_FreshLogEndsWithCompletedTurn(AgentVendorContract vendor)
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var (externalId, _) = await WriteFinishedLogAsync(server, vendor, repository.Path);

        var result = await HostApi.ImportSessionsAsync(server.Client, [new SessionImportKeyContract(vendor, externalId)], Token);
        var imported = result.Imported.Should().ContainSingle().Subject;
        await server.ScanObservedSessionsAsync(Token);
        var rescanned = await AgentApi.GetSessionAsync(server.Client, imported.Id, Token);

        imported.Status.Should().Be(AgentSessionStatusContract.Stopped);
        imported.LastResponseSequence.Should().NotBeNull();
        imported.ReviewedSequence.Should().Be(imported.LastResponseSequence);
        rescanned.Status.Should().Be(AgentSessionStatusContract.Stopped);
        rescanned.ReviewedSequence.Should().Be(rescanned.LastResponseSequence);
    }

    [Theory]
    [MemberData(nameof(Vendors))]
    public async Task ImportSessions_Should_ShowRunningRun_When_FreshLogIsMidTurn(AgentVendorContract vendor)
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var externalId = vendor == AgentVendorContract.Codex
            ? await WriteCodexLogAsync(server, repository.Path, "Keep working")
            : await WriteClaudeLogAsync(server, repository.Path, "Keep working");

        var result = await HostApi.ImportSessionsAsync(server.Client, [new SessionImportKeyContract(vendor, externalId)], Token);

        result.Imported.Should().ContainSingle().Which.Status.Should().Be(AgentSessionStatusContract.Running);
    }

    [Theory]
    [MemberData(nameof(Vendors))]
    public async Task ImportedRun_Should_BeIdleAndLeaveResponseUnread_When_LogGetsCompletedTurnAfterImport(AgentVendorContract vendor)
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var (externalId, log) = await WriteFinishedLogAsync(server, vendor, repository.Path);
        var result = await HostApi.ImportSessionsAsync(server.Client, [new SessionImportKeyContract(vendor, externalId)], Token);
        var imported = result.Imported.Should().ContainSingle().Subject;

        await File.AppendAllTextAsync(log, FinishedTurn(vendor, externalId, repository.Path, "Next step", "Next step done."), Token);
        await server.ScanObservedSessionsAsync(Token);
        var continued = await AgentApi.GetSessionAsync(server.Client, imported.Id, Token);

        continued.Status.Should().Be(AgentSessionStatusContract.Idle);
        continued.LastResponseSequence.Should().BeGreaterThan(imported.LastResponseSequence!.Value);
        continued.ReviewedSequence.Should().Be(imported.ReviewedSequence);
    }

    [Fact]
    public async Task ImportSessions_Should_AttachSessionToLaneforgeLane_When_CwdIsLaneWorktree()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var managed = await AgentApi.StartAsync(server.Client, registered.Id, "terminal-lane", "hello", Token);
        await AgentApi.WaitForEventsAsync(server.Client, managed.Id, list => AgentApi.IdleCount(list) == 1, Token);
        var externalId = await WriteCodexLogAsync(server, managed.Cwd, "Continue in the lane");

        var result = await HostApi.ImportSessionsAsync(
            server.Client,
            [new SessionImportKeyContract(AgentVendorContract.Codex, externalId)],
            Token);

        var imported = result.Imported.Should().ContainSingle().Subject;
        imported.RepositoryId.Should().Be(registered.Id);
        imported.LaneId.Should().Be(managed.LaneId);
        imported.Cwd.Should().Be(managed.Cwd);
    }

    [Fact]
    public async Task ImportSessions_Should_SkipSession_When_FolderIsNotRegisteredOrSessionUnknown()
    {
        using var unregistered = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var externalId = await WriteClaudeLogAsync(server, unregistered.Path, "Outside");

        var result = await HostApi.ImportSessionsAsync(server.Client, [Key(externalId), Key("unknown")], Token);

        result.Imported.Should().BeEmpty();
        result.Skipped.Should().BeEquivalentTo(
        [
            new SessionImportSkipContract(AgentVendorContract.ClaudeCode, externalId, SessionImportSkipReasonContract.NotRegistered),
            new SessionImportSkipContract(AgentVendorContract.ClaudeCode, "unknown", SessionImportSkipReasonContract.NotFound)
        ]);
        (await AgentApi.ListSessionsAsync(server.Client, Token)).Should().BeEmpty();
    }

    [Fact]
    public async Task ImportSessions_Should_Return400_When_NothingIsSelected()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);

        using var response = await server.Client.PostAsync(ApiRoutes.SessionImports.Collection, JsonBody("""{"sessions":[]}"""), Token);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await ProblemResponse.ReadAsync(response, Token)).ErrorCode.Should().Be(ErrorCodes.ValidationFailed);
    }

    [Fact]
    public async Task ImportSessions_Should_ShowSessionAgain_When_ItsRepositoryWasRemovedAndAddedBack()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var externalId = await WriteClaudeLogAsync(server, repository.Path, "Keep me");
        var imported = (await HostApi.ImportSessionsAsync(server.Client, [Key(externalId)], Token)).Imported.Single();

        using (var removed = await server.Client.DeleteAsync(HostApi.Route(ApiRoutes.Repositories.ById, registered.Id), Token))
        {
            removed.StatusCode.Should().Be(HttpStatusCode.NoContent);
        }

        var hidden = await AgentApi.ListSessionsAsync(server.Client, Token);
        var readded = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        await server.ScanObservedSessionsAsync(Token);
        var stillHidden = await AgentApi.ListSessionsAsync(server.Client, Token);
        var again = (await HostApi.ImportSessionsAsync(server.Client, [Key(externalId)], Token)).Imported.Single();

        hidden.Should().BeEmpty();
        stillHidden.Should().BeEmpty();
        (await AgentApi.GetSessionAsync(server.Client, imported.Id, Token)).RepositoryId.Should().Be(readded.Id);
        again.Id.Should().Be(imported.Id);
        (await AgentApi.GetEventsAsync(server.Client, imported.Id, Token)).Should().ContainSingle();
    }

    [Fact]
    public async Task Backfill_Should_AttachStoredSessionsInsideRegisteredRepositoriesOnce()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var inside = Guid.NewGuid();
        var outside = Guid.NewGuid();
        await server.InScopeAsync(async services =>
        {
            var writer = services.GetRequiredService<AgentSessionWriter>();
            var database = services.GetRequiredService<ILaneforgeDatabase>();
            await writer.AddAsync(LegacySession(inside, repository.Path), Token);
            await writer.AddAsync(LegacySession(outside, "/tmp/outside-laneforge"), Token);
            await database.SaveSettingAsync(SettingKeys.SessionRepositoriesAttached, null, Token);

            await services.GetRequiredService<SessionRepositoryBackfill>().RunOnceAsync(Token);
        });

        var sessions = await AgentApi.ListSessionsAsync(server.Client, Token);

        sessions.Should().ContainSingle().Which.Should().Match<AgentSessionContract>(
            session => session.Id == inside && session.RepositoryId == registered.Id);
        (await AgentApi.GetSessionAsync(server.Client, outside, Token)).RepositoryId.Should().BeNull();
    }

    [Fact]
    public async Task ScanSessions_Should_TitleSessionFromFirstPromptAndLatestCustomTitle_When_LogStartsWithLargeLines()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var untitled = await WriteLongClaudeLogAsync(server, repository.Path, customTitle: null);
        var titled = await WriteLongClaudeLogAsync(server, repository.Path, customTitle: "Parser rewrite");

        var sessions = (await HostApi.ScanSessionsAsync(server.Client, Token)).Folders.Single().Sessions;

        sessions.Single(session => session.ExternalSessionId == untitled).Should().Match<SessionImportCandidateContract>(
            session => session.Title == "Fix the flaky parser test" && session.Branch == "lf/parser"
                && session.FirstPrompt == "Fix the flaky parser test");
        sessions.Single(session => session.ExternalSessionId == titled).Title.Should().Be("Parser rewrite");
    }

    [Fact]
    public async Task ScanSessions_Should_SkipInjectedCodexInstructions_When_TitlingSession()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var externalId = Guid.NewGuid().ToString();
        await File.WriteAllTextAsync(
            ObservedLogs.CodexRolloutPath(server.CodexSessionsPath, externalId),
            ObservedLogs.CodexMeta(externalId, repository.Path)
            + ObservedLogs.CodexMessage("user", "# AGENTS.md instructions for the repository")
            + ObservedLogs.CodexMessage("user", "Add retry to the uploader"),
            Token);

        var candidate = (await HostApi.ScanSessionsAsync(server.Client, Token)).Folders.Single().Sessions.Single();

        candidate.Title.Should().Be("Add retry to the uploader");
    }

    [Fact]
    public async Task GetSessionImportDetails_Should_DescribeWholeTranscript()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var externalId = await WriteLongClaudeLogAsync(server, repository.Path, customTitle: "Parser rewrite");

        var details = await HostApi.GetSessionImportDetailsAsync(server.Client, AgentVendorContract.ClaudeCode, externalId, Token);

        details.Should().Match<GetSessionImportDetailsResponse>(
            response => response.Title == "Parser rewrite"
                && response.FirstPrompt == "Fix the flaky parser test"
                && response.MessageCount == 3
                && response.Model == "claude-sonnet-5-5"
                && response.Cwd == repository.Path
                && response.Branch == "lf/parser"
                && response.TranscriptPath.EndsWith($"{externalId}.jsonl")
                && !response.Truncated);
    }

    [Fact]
    public async Task ScanSessions_Should_TitleCodexSessionFromFirstPrompt_When_RolloutStartsWithLargeLines()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var externalId = await WriteLongCodexLogAsync(server, repository.Path);

        var candidate = (await HostApi.ScanSessionsAsync(server.Client, Token)).Folders.Single().Sessions.Single();

        candidate.Should().Match<SessionImportCandidateContract>(
            session => session.ExternalSessionId == externalId
                && session.Vendor == AgentVendorContract.Codex
                && session.Title == "Fix the flaky parser test"
                && session.Branch == "lf/parser"
                && session.FirstPrompt == "Fix the flaky parser test");
    }

    [Fact]
    public async Task GetSessionImportDetails_Should_DescribeWholeCodexRollout()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var externalId = await WriteLongCodexLogAsync(server, repository.Path);

        var details = await HostApi.GetSessionImportDetailsAsync(server.Client, AgentVendorContract.Codex, externalId, Token);

        details.Should().Match<GetSessionImportDetailsResponse>(
            response => response.Title == "Fix the flaky parser test"
                && response.FirstPrompt == "Fix the flaky parser test"
                && response.MessageCount == 3
                && response.Model == "gpt-5-codex"
                && response.Cwd == repository.Path
                && response.Branch == "lf/parser"
                && response.TranscriptPath.EndsWith($"{externalId}.jsonl")
                && !response.Truncated);
    }

    [Fact]
    public async Task GetSessionImportDetails_Should_Return404_When_CodexSessionIsUnknown()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);

        using var response = await server.Client.GetAsync($"{ApiRoutes.SessionImports.Collection}/{AgentVendorContract.Codex}/unknown", Token);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.Content.ReadAsStringAsync(Token)).Should().Contain(ErrorCodes.SessionImportNotFound);
    }

    [Fact]
    public async Task GetSessionImportDetails_Should_Return404_When_SessionIsUnknown()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);

        using var response = await server.Client.GetAsync($"{ApiRoutes.SessionImports.Collection}/ClaudeCode/unknown", Token);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.Content.ReadAsStringAsync(Token)).Should().Contain(ErrorCodes.SessionImportNotFound);
    }

    private static AgentSession LegacySession(Guid id, string cwd) =>
        new(
            id,
            AgentSessionKind.Observed,
            AgentVendor.ClaudeCode,
            null,
            null,
            id.ToString(),
            cwd,
            null,
            AgentSessionStatus.Stopped,
            "Legacy",
            null,
            DateTimeOffset.UtcNow,
            DateTimeOffset.UtcNow);

    private static SessionImportKeyContract Key(string externalId) => new(AgentVendorContract.ClaudeCode, externalId);

    private static StringContent JsonBody(string body) => new(body, System.Text.Encoding.UTF8, "application/json");

    private static async Task<string> WriteLongClaudeLogAsync(HostTestServer server, string cwd, string? customTitle)
    {
        var externalId = Guid.NewGuid().ToString();
        var escapedCwd = cwd.Replace("\\", "\\\\");
        var padding = new string('x', 200 * 1024);
        string Line(string body) => "{\"sessionId\":\"" + externalId + "\",\"cwd\":\"" + escapedCwd + "\",\"gitBranch\":\"lf/parser\",\"isSidechain\":false," + body + "}\n";
        var content = Line("\"type\":\"attachment\",\"attachment\":{\"content\":\"" + padding + "\"}")
            + Line("\"type\":\"user\",\"message\":{\"role\":\"user\",\"content\":\"<system-reminder>context</system-reminder>\"}")
            + Line("\"type\":\"user\",\"message\":{\"role\":\"user\",\"content\":\"Fix the flaky parser test\"}")
            + Line("\"type\":\"assistant\",\"message\":{\"id\":\"m1\",\"role\":\"assistant\",\"model\":\"claude-sonnet-5-5\",\"content\":[{\"type\":\"text\",\"text\":\"Looking at it.\"}],\"usage\":{\"input_tokens\":10,\"output_tokens\":5}}")
            + Line("\"type\":\"attachment\",\"attachment\":{\"content\":\"" + padding + "\"}")
            + Line("\"type\":\"user\",\"message\":{\"role\":\"user\",\"content\":\"Also check the lexer\"}")
            + (customTitle is null ? "" : "{\"type\":\"custom-title\",\"customTitle\":\"" + customTitle + "\",\"sessionId\":\"" + externalId + "\"}\n");
        await File.WriteAllTextAsync(ObservedLogs.ClaudeLogPath(server.ClaudeProjectsPath, cwd, externalId), content, Token);
        return externalId;
    }

    private static async Task<string> WriteLongCodexLogAsync(HostTestServer server, string cwd)
    {
        var externalId = Guid.NewGuid().ToString();
        var escapedCwd = cwd.Replace("\\", "\\\\");
        var padding = new string('x', 200 * 1024);
        var content = "{\"timestamp\":\"2026-11-22T10:00:00Z\",\"type\":\"session_meta\",\"payload\":{\"id\":\"" + externalId + "\",\"cwd\":\"" + escapedCwd
            + "\",\"cli_version\":\"0.171.0\",\"base_instructions\":{\"text\":\"" + padding + "\"},\"git\":{\"branch\":\"lf/parser\"}}}\n"
            + ObservedLogs.CodexMessage("user", "# AGENTS.md instructions for the repository\n\n" + padding)
            + "{\"timestamp\":\"2026-11-22T10:00:01Z\",\"type\":\"turn_context\",\"payload\":{\"cwd\":\"" + escapedCwd + "\",\"model\":\"gpt-5-codex\"}}\n"
            + ObservedLogs.CodexMessage("user", "Fix the flaky parser test")
            + ObservedLogs.CodexMessage("assistant", "Looking at it.")
            + "{\"timestamp\":\"2026-11-22T10:00:02Z\",\"type\":\"event_msg\",\"payload\":{\"type\":\"token_count\",\"info\":{\"total_token_usage\":{\"input_tokens\":10,\"cached_input_tokens\":0,\"output_tokens\":5,\"reasoning_output_tokens\":0,\"total_tokens\":15},\"last_token_usage\":{\"input_tokens\":10,\"cached_input_tokens\":0,\"output_tokens\":5,\"reasoning_output_tokens\":0,\"total_tokens\":15},\"model_context_window\":272000}}}\n"
            + ObservedLogs.CodexTaskComplete()
            + ObservedLogs.CodexMessage("user", "Also check the lexer");
        await File.WriteAllTextAsync(ObservedLogs.CodexRolloutPath(server.CodexSessionsPath, externalId), content, Token);
        return externalId;
    }

    private static async Task<string> WriteClaudeLogAsync(HostTestServer server, string cwd, string prompt)
    {
        var externalId = Guid.NewGuid().ToString();
        await File.WriteAllTextAsync(
            ObservedLogs.ClaudeLogPath(server.ClaudeProjectsPath, cwd, externalId),
            ObservedLogs.ClaudeUser(externalId, cwd, prompt),
            Token);
        return externalId;
    }

    private static async Task<(string ExternalId, string Path)> WriteFinishedLogAsync(HostTestServer server, AgentVendorContract vendor, string cwd)
    {
        var externalId = Guid.NewGuid().ToString();
        var turn = FinishedTurn(vendor, externalId, cwd, "Fix the build", "The build is fixed.");
        var (path, content) = vendor == AgentVendorContract.Codex
            ? (ObservedLogs.CodexRolloutPath(server.CodexSessionsPath, externalId), ObservedLogs.CodexMeta(externalId, cwd) + turn)
            : (ObservedLogs.ClaudeLogPath(server.ClaudeProjectsPath, cwd, externalId), turn);
        await File.WriteAllTextAsync(path, content, Token);
        return (externalId, path);
    }

    private static string FinishedTurn(AgentVendorContract vendor, string externalId, string cwd, string prompt, string answer) =>
        vendor == AgentVendorContract.Codex
            ? ObservedLogs.CodexMessage("user", prompt) + ObservedLogs.CodexMessage("assistant", answer) + ObservedLogs.CodexTaskComplete()
            : ObservedLogs.ClaudeUser(externalId, cwd, prompt) + ObservedLogs.ClaudeFinalAssistant(externalId, cwd, answer);

    private static async Task<string> WriteCodexLogAsync(HostTestServer server, string cwd, string prompt)
    {
        var externalId = Guid.NewGuid().ToString();
        await File.WriteAllTextAsync(
            ObservedLogs.CodexRolloutPath(server.CodexSessionsPath, externalId),
            ObservedLogs.CodexMeta(externalId, cwd) + ObservedLogs.CodexMessage("user", prompt),
            Token);
        return externalId;
    }
}
