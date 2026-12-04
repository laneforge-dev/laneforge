using Laneforge.Core.Agents.Verification;

namespace Laneforge.Core.UnitTests.Tests.Agents;

public sealed class VerificationCommandsTests
{
    [Theory]
    [InlineData("dotnet test")]
    [InlineData("rtk bypass dotnet test --solution backend/Laneforge.slnx")]
    [InlineData("rtk dotnet build backend/Laneforge.slnx")]
    [InlineData("pnpm --dir desktop/ui test")]
    [InlineData("pnpm run build")]
    [InlineData("npm run test:unit")]
    [InlineData("cd backend && cargo check")]
    [InlineData("CI=1 go test ./...")]
    [InlineData("python -m pytest tests")]
    [InlineData("npx vitest run")]
    [InlineData("/usr/local/bin/pytest -q")]
    public void IsVerification_Should_ReturnTrue_When_CommandRunsTestsOrBuilds(string command) =>
        VerificationCommands.IsVerification(command).Should().BeTrue();

    [Theory]
    [InlineData("git status")]
    [InlineData("rtk cat README.md")]
    [InlineData("dotnet restore")]
    [InlineData("pnpm install")]
    [InlineData("cargo fmt")]
    [InlineData("echo test")]
    public void IsVerification_Should_ReturnFalse_When_CommandDoesNotVerify(string command) =>
        VerificationCommands.IsVerification(command).Should().BeFalse();

    [Fact]
    public void CommandOf_Should_ReadCommand_When_ClaudeBashOrCodexCommandRuns()
    {
        VerificationCommands.CommandOf(new AgentEvent(AgentEventKind.ToolUse, ToolName: "Bash", ToolInput: """{"command":"dotnet test"}"""))
            .Should().Be("dotnet test");
        VerificationCommands.CommandOf(new AgentEvent(AgentEventKind.ToolUse, ToolName: "commandExecution", ToolInput: """{"command":"pnpm test"}"""))
            .Should().Be("pnpm test");
        VerificationCommands.CommandOf(new AgentEvent(AgentEventKind.ToolUse, ToolName: "Read", ToolInput: """{"command":"dotnet test"}"""))
            .Should().BeNull();
    }
}
