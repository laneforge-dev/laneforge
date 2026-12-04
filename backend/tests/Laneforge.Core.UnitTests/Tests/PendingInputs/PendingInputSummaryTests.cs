using Laneforge.Core.PendingInputs;
using Laneforge.Core.PendingInputs.Models;

namespace Laneforge.Core.UnitTests.Tests.PendingInputs;

public sealed class PendingInputSummaryTests
{
    private static readonly PendingInputRequest Command =
        new("r1", PendingInputKind.Approval, "Run a command", "git commit\n-m x", ToolName: "Bash");

    [Fact]
    public void Describe_Should_NameCommand_When_ApprovalIsAllowed()
    {
        PendingInputSummary.Describe(Command, new PendingInputAnswer(PendingInputDecision.Allow))
            .Should().Be("Allowed Run a command: git commit");
        PendingInputSummary.Describe(Command, new PendingInputAnswer(PendingInputDecision.AllowForSession))
            .Should().Be("Allowed for this session: Run a command: git commit");
    }

    [Fact]
    public void Describe_Should_AddMessage_When_ApprovalIsDenied()
    {
        PendingInputSummary.Describe(Command, new PendingInputAnswer(PendingInputDecision.Deny, "not yet"))
            .Should().Be("Denied Run a command: git commit: not yet");
    }

    [Fact]
    public void Describe_Should_ListAnswers_When_QuestionIsAnswered()
    {
        var question = new PendingInputRequest("r2", PendingInputKind.Question, "Which color?");

        PendingInputSummary.Describe(
                question,
                new PendingInputAnswer(PendingInputDecision.Allow) { Answers = new Dictionary<string, string> { ["Which color?"] = "Red" } })
            .Should().Be("Answered: Which color? → Red");
    }

    [Fact]
    public void Describe_Should_NameMode_When_PlanIsApproved()
    {
        var plan = new PendingInputRequest("r3", PendingInputKind.Plan, "Review the plan", "1. x");

        PendingInputSummary.Describe(plan, new PendingInputAnswer(PendingInputDecision.Allow))
            .Should().Be("Approved the plan (acceptEdits)");
        PendingInputSummary.Describe(plan, new PendingInputAnswer(PendingInputDecision.Deny, "smaller steps"))
            .Should().Be("Kept planning: smaller steps");
    }
}
