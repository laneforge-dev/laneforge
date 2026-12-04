using Laneforge.Core.PendingInputs.Models;

namespace Laneforge.Core.UnitTests.Tests.Agents;

public sealed class ClaudePermissionRequestTests
{
    private const string BashRequestLine =
        """{"type":"control_request","request_id":"req_1","request":{"subtype":"can_use_tool","tool_name":"Bash","input":{"command":"git commit -m \"x\"","description":"Commit the change"},"permission_suggestions":[{"type":"addRules","rules":[{"toolName":"Bash","ruleContent":"git commit:*"}],"behavior":"allow","destination":"localSettings"}],"tool_use_id":"toolu_1"}}""";

    private const string QuestionRequestLine =
        """{"type":"control_request","request_id":"req_2","request":{"subtype":"can_use_tool","tool_name":"AskUserQuestion","input":{"questions":[{"question":"Which framework?","header":"Framework","multiSelect":true,"options":[{"label":"React","description":"Components"},{"label":"Vue"}]}]},"tool_use_id":"toolu_2"}}""";

    private const string PlanRequestLine =
        """{"type":"control_request","request_id":"req_3","request":{"subtype":"can_use_tool","tool_name":"ExitPlanMode","input":{"plan":"1. Do it"},"tool_use_id":"toolu_3","agent_id":"agent_7"}}""";

    [Fact]
    public void Parse_Should_ReturnApprovalRequest_When_BashNeedsPermission()
    {
        var parser = new ClaudeCodeEventParser();

        var agentEvent = parser.Parse(BashRequestLine).Should().ContainSingle().Which;

        agentEvent.Kind.Should().Be(AgentEventKind.InputRequested);
        agentEvent.RequestId.Should().Be("req_1");
        var request = agentEvent.InputRequest!;
        request.Kind.Should().Be(PendingInputKind.Approval);
        request.Title.Should().Be("Run a command");
        request.Detail.Should().Be("git commit -m \"x\"");
        request.Reason.Should().Be("Commit the change");
        request.ToolName.Should().Be("Bash");
        request.ToolUseId.Should().Be("toolu_1");
        request.CanAllowForSession.Should().BeTrue();
        request.IsSubagent.Should().BeFalse();
        request.Questions.Should().BeEmpty();
    }

    [Fact]
    public void Parse_Should_ReturnQuestionWithOptions_When_AskUserQuestionArrives()
    {
        var request = new ClaudeCodeEventParser().Parse(QuestionRequestLine).Single().InputRequest!;

        request.Kind.Should().Be(PendingInputKind.Question);
        request.Title.Should().Be("Which framework?");
        request.CanAllowForSession.Should().BeFalse();
        var question = request.Questions.Should().ContainSingle().Which;
        question.Header.Should().Be("Framework");
        question.MultiSelect.Should().BeTrue();
        question.Options.Should().Equal(new PendingInputOption("React", "Components"), new PendingInputOption("Vue", null));
    }

    [Fact]
    public void Parse_Should_ReturnPlanFromSubagent_When_ExitPlanModeArrives()
    {
        var request = new ClaudeCodeEventParser().Parse(PlanRequestLine).Single().InputRequest!;

        request.Kind.Should().Be(PendingInputKind.Plan);
        request.Title.Should().Be("Review the plan");
        request.Detail.Should().Be("1. Do it");
        request.IsSubagent.Should().BeTrue();
    }

    [Fact]
    public void Parse_Should_ReturnCancelOnlyForKnownRequests_When_CancelArrives()
    {
        var parser = new ClaudeCodeEventParser();
        parser.Parse(BashRequestLine);

        var unknown = parser.Parse("""{"type":"control_cancel_request","request_id":"other"}""");
        var known = parser.Parse("""{"type":"control_cancel_request","request_id":"req_1"}""");

        unknown.Should().BeEmpty();
        known.Should().Equal(new AgentEvent(AgentEventKind.InputCancelled, RequestId: "req_1"));
        parser.TakePending("req_1").Should().BeNull();
    }

    [Fact]
    public void Parse_Should_IgnoreOtherControlRequests_When_SubtypeIsNotCanUseTool()
    {
        var parser = new ClaudeCodeEventParser();

        parser.Parse("""{"type":"control_request","request_id":"x","request":{"subtype":"hook_callback"}}""").Should().BeEmpty();
        parser.Parse("""{"type":"control_response","response":{"subtype":"success","request_id":"r"}}""").Should().BeEmpty();
    }

    [Fact]
    public void PermissionResponse_Should_EchoInput_When_Allowed()
    {
        var line = Respond(BashRequestLine, "req_1", new PendingInputAnswer(PendingInputDecision.Allow));

        line.Should().Be(
            """{"type":"control_response","response":{"subtype":"success","request_id":"req_1","response":{"behavior":"allow","updatedInput":{"command":"git commit -m \u0022x\u0022","description":"Commit the change"}}}}""");
    }

    [Fact]
    public void PermissionResponse_Should_AddSessionRules_When_AllowedForSession()
    {
        var line = Respond(BashRequestLine, "req_1", new PendingInputAnswer(PendingInputDecision.AllowForSession));

        line.Should().Contain(
            """updatedPermissions":[{"type":"addRules","rules":[{"toolName":"Bash","ruleContent":"git commit:*"}],"behavior":"allow","destination":"session"}]""");
    }

    [Fact]
    public void PermissionResponse_Should_SendMessage_When_Denied()
    {
        var withMessage = Respond(BashRequestLine, "req_1", new PendingInputAnswer(PendingInputDecision.Deny, "Use a branch"));
        var withoutMessage = Respond(BashRequestLine, "req_1", new PendingInputAnswer(PendingInputDecision.Deny));

        withMessage.Should().EndWith("""{"behavior":"deny","message":"Use a branch"}}}""");
        withoutMessage.Should().EndWith("""{"behavior":"deny","message":"The user denied this in Laneforge."}}}""");
    }

    [Fact]
    public void PermissionResponse_Should_KeepQuestionsAndAddAnswers_When_QuestionIsAnswered()
    {
        var line = Respond(
            QuestionRequestLine,
            "req_2",
            new PendingInputAnswer(PendingInputDecision.Allow)
            {
                Answers = new Dictionary<string, string> { ["Which framework?"] = "React, Vue" }
            });

        line.Should().Contain("""updatedInput":{"questions":[{"question":"Which framework?",""");
        line.Should().Contain("""answers":{"Which framework?":"React, Vue"}""");
    }

    [Fact]
    public void PermissionResponse_Should_SetMode_When_PlanIsApproved()
    {
        var approved = Respond(PlanRequestLine, "req_3", new PendingInputAnswer(PendingInputDecision.Allow, PlanMode: AgentModes.Default));
        var rejected = Respond(PlanRequestLine, "req_3", new PendingInputAnswer(PendingInputDecision.Deny));

        approved.Should().Contain(
            """{"behavior":"allow","updatedInput":{"plan":"1. Do it"},"updatedPermissions":[{"type":"setMode","mode":"default","destination":"session"}]}""");
        rejected.Should().EndWith("""{"behavior":"deny","message":"The user wants you to keep planning."}}}""");
    }

    private static string Respond(string requestLine, string requestId, PendingInputAnswer answer)
    {
        var parser = new ClaudeCodeEventParser();
        parser.Parse(requestLine);
        var pending = parser.TakePending(requestId)!;
        return ClaudeCodeMessages.PermissionResponse(requestId, ClaudePermissionResponses.Create(pending, answer));
    }
}
