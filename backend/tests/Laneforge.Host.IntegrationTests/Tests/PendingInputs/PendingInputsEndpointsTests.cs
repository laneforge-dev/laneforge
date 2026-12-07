using Laneforge.Contracts.Features.PendingInputs.Endpoints.AnswerPendingInput;
using Laneforge.Contracts.Features.PendingInputs.Models;

namespace Laneforge.Host.IntegrationTests.Tests.PendingInputs;

public sealed class PendingInputsEndpointsTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task AnswerPendingInput_Should_LetAgentRunCommand_When_Allowed()
    {
        await using var context = await AgentContext.StartAsync("ASK:git commit");

        var approval = await PendingInputApi.WaitForAsync(context.Client, context.SessionId, PendingInputKindContract.Approval, Token);
        var answered = await PendingInputApi.AnswerAsync(
            context.Client,
            approval.Id,
            new AnswerPendingInputRequest(PendingInputDecisionContract.Allow, null, null, null),
            Token);
        var events = await context.WaitForTextAndResolutionAsync("allowed: git commit");

        approval.Title.Should().Be("Run a command");
        approval.Detail.Should().Be("git commit");
        approval.Source.Should().Be(PendingInputSourceContract.Managed);
        approval.CanAllowForSession.Should().BeTrue();
        answered.Status.Should().Be(PendingInputStatusContract.Answered);
        events.Should().ContainSingle(agentEvent => agentEvent.Kind == AgentEventKindContract.InputResolved)
            .Which.Text.Should().Be("Allowed Run a command: git commit");
        (await PendingInputApi.ListAsync(context.Client, Token))
            .Should().NotContain(input => input.Kind == PendingInputKindContract.Approval);
    }

    [Fact]
    public async Task GetPendingInputs_Should_ReturnDecidedInputs_When_StateIsResolved()
    {
        await using var context = await AgentContext.StartAsync("ASK:git push");

        var approval = await PendingInputApi.WaitForAsync(context.Client, context.SessionId, PendingInputKindContract.Approval, Token);
        await PendingInputApi.AnswerAsync(
            context.Client,
            approval.Id,
            new AnswerPendingInputRequest(PendingInputDecisionContract.Deny, null, null, null),
            Token);
        var resolved = await context.Client.GetFromJsonAsync(
            $"{ApiRoutes.PendingInputs.Collection}?state=resolved&limit=5",
            LaneforgeJsonContext.Default.IReadOnlyListPendingInputContract,
            Token);
        using var invalid = await context.Client.GetAsync($"{ApiRoutes.PendingInputs.Collection}?state=closed", Token);

        var decided = resolved.Should().ContainSingle(input => input.Id == approval.Id).Subject;
        decided.Status.Should().Be(PendingInputStatusContract.Answered);
        decided.Decision.Should().Be(PendingInputDecisionContract.Deny);
        decided.Title.Should().Be("Run a command");
        decided.SessionId.Should().Be(context.SessionId);
        decided.ResolvedAt.Should().NotBeNull();
        invalid.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task AnswerPendingInput_Should_SendSessionRules_When_AllowedForSession()
    {
        await using var context = await AgentContext.StartAsync("ASK:npm test");

        var approval = await PendingInputApi.WaitForAsync(context.Client, context.SessionId, PendingInputKindContract.Approval, Token);
        await PendingInputApi.AnswerAsync(
            context.Client,
            approval.Id,
            new AnswerPendingInputRequest(PendingInputDecisionContract.AllowForSession, null, null, null),
            Token);

        await context.WaitForTextAsync("allowed for session: npm test");
    }

    [Theory]
    [InlineData(PendingInputDecisionContract.Allow, "accept")]
    [InlineData(PendingInputDecisionContract.AllowForSession, "acceptForSession")]
    [InlineData(PendingInputDecisionContract.Deny, "decline")]
    public async Task AnswerPendingInput_Should_SendDecisionToCodexCommandApproval(
        PendingInputDecisionContract decision,
        string expected)
    {
        await using var context = await AgentContext.StartAsync("APPROVE command", AgentVendorContract.Codex);

        var approval = await PendingInputApi.WaitForAsync(context.Client, context.SessionId, PendingInputKindContract.Approval, Token);
        await PendingInputApi.AnswerAsync(
            context.Client,
            approval.Id,
            new AnswerPendingInputRequest(decision, null, null, null),
            Token);
        var events = await context.WaitForTextAsync("echo: APPROVE command");

        approval.Title.Should().Be("Run a command");
        approval.Detail.Should().Be("rm -rf build");
        approval.Reason.Should().Contain("remove generated output").And.Contain("Folder:");
        approval.CanAllowForSession.Should().BeTrue();
        events.Should().Contain(agentEvent => agentEvent.Kind == AgentEventKindContract.ToolResult && agentEvent.Text == expected);
    }

    [Fact]
    public async Task AnswerPendingInput_Should_SendDecisionToCodexFileChangeApproval()
    {
        await using var context = await AgentContext.StartAsync("APPROVEFILE changes", AgentVendorContract.Codex);

        var approval = await PendingInputApi.WaitForAsync(context.Client, context.SessionId, PendingInputKindContract.Approval, Token);
        await PendingInputApi.AnswerAsync(
            context.Client,
            approval.Id,
            new AnswerPendingInputRequest(PendingInputDecisionContract.Allow, null, null, null),
            Token);
        await context.WaitForTextAsync("decision: accept");

        approval.Title.Should().Be("Apply file changes");
        approval.Detail.Should().Be("/outside");
        approval.Reason.Should().Be("write generated files");
        approval.CanAllowForSession.Should().BeTrue();
    }

    [Fact]
    public async Task AnswerPendingInput_Should_PassMessage_When_Denied()
    {
        await using var context = await AgentContext.StartAsync("ASK:rm -rf build");

        var approval = await PendingInputApi.WaitForAsync(context.Client, context.SessionId, PendingInputKindContract.Approval, Token);
        await PendingInputApi.AnswerAsync(
            context.Client,
            approval.Id,
            new AnswerPendingInputRequest(PendingInputDecisionContract.Deny, "keep the build", null, null),
            Token);
        var events = await context.WaitForTextAndResolutionAsync("denied: keep the build");

        events.Single(agentEvent => agentEvent.Kind == AgentEventKindContract.InputResolved).IsError.Should().BeTrue();
    }

    [Fact]
    public async Task AnswerPendingInput_Should_Return409_When_AnsweredTwice()
    {
        await using var context = await AgentContext.StartAsync("ASK:ls");
        var approval = await PendingInputApi.WaitForAsync(context.Client, context.SessionId, PendingInputKindContract.Approval, Token);
        var allow = new AnswerPendingInputRequest(PendingInputDecisionContract.Allow, null, null, null);
        await PendingInputApi.AnswerAsync(context.Client, approval.Id, allow, Token);

        using var second = await PendingInputApi.PostAnswerAsync(context.Client, approval.Id, allow, Token);

        second.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await ProblemResponse.ReadAsync(second, Token)).ErrorCode.Should().Be(ErrorCodes.PendingInputResolved);
    }

    [Fact]
    public async Task AnswerPendingInput_Should_SendSelectedOption_When_QuestionIsAnswered()
    {
        await using var context = await AgentContext.StartAsync("QUESTION");

        var question = await PendingInputApi.WaitForAsync(context.Client, context.SessionId, PendingInputKindContract.Question, Token);
        await PendingInputApi.AnswerAsync(
            context.Client,
            question.Id,
            new AnswerPendingInputRequest(
                PendingInputDecisionContract.Allow,
                null,
                new Dictionary<string, string> { ["Which color?"] = "Blue" },
                null),
            Token);

        await context.WaitForTextAsync("answer: Blue");
        question.Questions.Should().ContainSingle().Which.Options.Select(option => option.Label).Should().Equal("Red", "Blue");
    }

    [Fact]
    public async Task AnswerPendingInput_Should_SwitchMode_When_PlanIsApproved()
    {
        await using var context = await AgentContext.StartAsync("PLAN");

        var plan = await PendingInputApi.WaitForAsync(context.Client, context.SessionId, PendingInputKindContract.Plan, Token);
        await PendingInputApi.AnswerAsync(
            context.Client,
            plan.Id,
            new AnswerPendingInputRequest(PendingInputDecisionContract.Allow, null, null, "acceptEdits"),
            Token);
        await context.WaitForTextAsync("plan approved: acceptEdits");

        plan.Detail.Should().Be("1. Write the code");
        await AgentApi.WaitForEventsAsync(
            context.Client,
            context.SessionId,
            list => list.Any(agentEvent => agentEvent is { Kind: AgentEventKindContract.ModeChanged, Text: "acceptEdits" }),
            Token);
    }

    [Fact]
    public async Task AnswerPendingInput_Should_Return400_When_PlanModeIsUnknown()
    {
        await using var context = await AgentContext.StartAsync("PLAN");
        var plan = await PendingInputApi.WaitForAsync(context.Client, context.SessionId, PendingInputKindContract.Plan, Token);

        using var response = await PendingInputApi.PostAnswerAsync(
            context.Client,
            plan.Id,
            new AnswerPendingInputRequest(PendingInputDecisionContract.Allow, null, null, "yolo"),
            Token);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task SendAgentMessage_Should_DenyOpenRequestWithPrompt_When_AgentIsWaiting()
    {
        await using var context = await AgentContext.StartAsync("ASK:git push");
        await PendingInputApi.WaitForAsync(context.Client, context.SessionId, PendingInputKindContract.Approval, Token);

        using var response = await AgentApi.PostMessageAsync(context.Client, context.SessionId, "push later", Token);
        await context.WaitForTextAsync("denied: push later");

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
    }

    [Fact]
    public async Task PendingInput_Should_Disappear_When_AgentCancelsRequest()
    {
        await using var context = await AgentContext.StartAsync("CANCELASK");

        await context.WaitForTextAsync("cancelled");

        (await PendingInputApi.ListAsync(context.Client, Token))
            .Should().NotContain(input => input.SessionId == context.SessionId && input.Kind == PendingInputKindContract.Approval);
    }

    [Fact]
    public async Task PendingInput_Should_EndWithSession_When_AgentIsStopped()
    {
        await using var context = await AgentContext.StartAsync("ASK:make");
        await PendingInputApi.WaitForAsync(context.Client, context.SessionId, PendingInputKindContract.Approval, Token);

        await AgentApi.StopAsync(context.Client, context.SessionId, Token);

        (await PendingInputApi.ListAsync(context.Client, Token)).Should().NotContain(input => input.SessionId == context.SessionId);
    }

    [Fact]
    public async Task IdleInput_Should_SendNextPrompt_When_Answered()
    {
        await using var context = await AgentContext.StartAsync("hello");

        var idle = await PendingInputApi.WaitForAsync(context.Client, context.SessionId, PendingInputKindContract.Idle, Token);
        await PendingInputApi.AnswerAsync(
            context.Client,
            idle.Id,
            new AnswerPendingInputRequest(PendingInputDecisionContract.Allow, "again", null, null),
            Token);
        await context.WaitForTextAsync("echo: again");

        idle.Title.Should().Be("Waiting for your next message");
        idle.Detail.Should().Be("echo: hello");
    }

    [Fact]
    public async Task IdleInput_Should_ShowLatestTurn_When_ATurnEndsWhileIdleIsOpen()
    {
        await using var context = await AgentContext.StartAsync("TWOTURNS");

        var inputs = await Eventually.WaitForAsync(
            () => PendingInputApi.ListAsync(context.Client, Token),
            list => list.Any(input => input.SessionId == context.SessionId && input.Detail == "second turn"),
            list => $"The idle request did not show the latest turn: {string.Join(", ", list.Select(input => input.Detail))}",
            TimeSpan.FromSeconds(15),
            TimeSpan.FromMilliseconds(50),
            Token);

        inputs.Where(input => input.SessionId == context.SessionId).Should().ContainSingle()
            .Which.Kind.Should().Be(PendingInputKindContract.Idle);
    }

    [Fact]
    public async Task DismissPendingInput_Should_RemoveIdleButRejectApproval()
    {
        await using var context = await AgentContext.StartAsync("hello");
        var idle = await PendingInputApi.WaitForAsync(context.Client, context.SessionId, PendingInputKindContract.Idle, Token);

        using var dismissed = await PendingInputApi.PostDismissAsync(context.Client, idle.Id, Token);
        using var sent = await AgentApi.PostMessageAsync(context.Client, context.SessionId, "ASK:ls", Token);
        var approval = await PendingInputApi.WaitForAsync(context.Client, context.SessionId, PendingInputKindContract.Approval, Token);
        using var rejected = await PendingInputApi.PostDismissAsync(context.Client, approval.Id, Token);

        dismissed.StatusCode.Should().Be(HttpStatusCode.OK);
        rejected.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await ProblemResponse.ReadAsync(rejected, Token)).ErrorCode.Should().Be(ErrorCodes.PendingInputNotDismissable);
    }

    private sealed class AgentContext : IAsyncDisposable
    {
        private readonly GitTestRepository _repository;
        private readonly HostTestServer _server;

        private AgentContext(GitTestRepository repository, HostTestServer server, Guid sessionId)
        {
            _repository = repository;
            _server = server;
            SessionId = sessionId;
        }

        public HttpClient Client => _server.Client;

        public Guid SessionId { get; }

        public static async Task<AgentContext> StartAsync(
            string prompt,
            AgentVendorContract vendor = AgentVendorContract.ClaudeCode)
        {
            var repository = GitTestRepository.Create();
            var server = await HostTestServer.StartAsync(cancellationToken: Token);
            var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
            var session = await AgentApi.StartAsync(
                server.Client,
                registered.Id,
                $"lane-{Guid.NewGuid():N}"[..12],
                prompt,
                Token,
                vendor);
            return new AgentContext(repository, server, session.Id);
        }

        public Task<IReadOnlyList<AgentEventContract>> WaitForTextAsync(string text) =>
            AgentApi.WaitForEventsAsync(
                Client,
                SessionId,
                list => list.Any(agentEvent => agentEvent.Kind == AgentEventKindContract.Text && agentEvent.Text == text),
                Token);

        public Task<IReadOnlyList<AgentEventContract>> WaitForTextAndResolutionAsync(string text) =>
            AgentApi.WaitForEventsAsync(
                Client,
                SessionId,
                list => list.Any(agentEvent => agentEvent.Kind == AgentEventKindContract.Text && agentEvent.Text == text)
                    && list.Any(agentEvent => agentEvent.Kind == AgentEventKindContract.InputResolved),
                Token);

        public async ValueTask DisposeAsync()
        {
            await _server.DisposeAsync();
            _repository.Dispose();
        }
    }
}
