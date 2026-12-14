using Laneforge.Agents.Models.Events;
using Laneforge.App.Sessions.Models;
using Laneforge.App.Sessions.Verification;

namespace Laneforge.App.UnitTests.Sessions;

public sealed class VerificationCommandsTests
{
    [Theory]
    [InlineData("""{"command":"dotnet test backend/Laneforge.slnx"}""", "dotnet test backend/Laneforge.slnx")]
    [InlineData("""{"cmd":"rtk pnpm test"}""", "rtk pnpm test")]
    [InlineData("cd ui && pnpm build", "cd ui && pnpm build")]
    [InlineData("""{"command":"cargo clippy"}""", "cargo clippy")]
    public void Verification_commands_are_found(string input, string expected) =>
        VerificationCommands.Find(Call(input)).Should().Be(expected);

    [Theory]
    [InlineData("""{"command":"ls -la"}""")]
    [InlineData("""{"command":"git status"}""")]
    [InlineData("")]
    public void Other_commands_are_ignored(string input) =>
        VerificationCommands.Find(Call(input)).Should().BeNull();

    [Fact]
    public void Non_command_tools_are_ignored() =>
        VerificationCommands.Find(new AgentToolCall("t1", "Edit", AgentToolCategory.Edit, """{"command":"dotnet test"}""", null)).Should().BeNull();

    [Fact]
    public void Long_commands_are_cut() =>
        VerificationCommands.Display("dotnet test " + new string('x', 600)).Should().HaveLength(VerificationCommands.MaximumCommandLength);

    [Fact]
    public void Step_records_the_result_of_the_matching_tool()
    {
        var session = new AgentSessionRecord();
        var call = Call("""{"command":"dotnet test"}""");

        VerificationStep.Start(session, new ToolStarted(call));
        VerificationStep.Finish(session, new ToolFinished("other", null, false, null, []), DateTimeOffset.UnixEpoch);
        session.LastVerificationCommand.Should().BeNull();
        VerificationStep.Finish(session, new ToolFinished(call.ToolUseId, null, true, null, []), DateTimeOffset.UnixEpoch);

        session.LastVerificationCommand.Should().Be("dotnet test");
        session.LastVerificationPassed.Should().BeFalse();
        session.PendingVerificationToolUseId.Should().BeNull();
    }

    private static AgentToolCall Call(string input) => new("t1", "Bash", AgentToolCategory.Command, input, null);
}
