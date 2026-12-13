using System.Text.Json;
using Laneforge.Core.Abstraction.Agents;
using Laneforge.Core.Agents.Common.ProcessLaunch;
using Laneforge.Host.Features.LaneGit.Services;

namespace Laneforge.Host.IntegrationTests.Tests.LaneGit;

public sealed class PullRequestProcessRunnerTests : IDisposable
{
    private static readonly IAgentProcessLauncher Launcher =
        OperatingSystem.IsWindows() ? new WindowsAgentProcessLauncher() : new UnixAgentProcessLauncher();

    private static readonly string[] Arguments = ["pr", "create", "--title", "Fix \"quotes\" & 100% <done>", @"C:\a b\"];

    private readonly string _directory = Directory.CreateTempSubdirectory("laneforge-pr-").FullName;
    private readonly PullRequestProcessRunner _runner = new(Launcher);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task RunAsync_Should_PassArgumentsUnchanged_When_TargetIsExecutable()
    {
        var result = await _runner.RunAsync(FakeAgentExecutables.Arguments, _directory, Arguments, Token);

        result.Started.Should().BeTrue();
        result.ExitCode.Should().Be(0);
        Lines(result.StandardOutput).Should().Equal(Arguments);
    }

    [Fact]
    public async Task RunAsync_Should_PassArgumentsUnchanged_When_TargetIsCmdShim()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Command shims exist on Windows only.");
        var shim = Path.Combine(_directory, "gh.cmd");
        await File.WriteAllTextAsync(shim, $"@\"{FakeAgentExecutables.Arguments}\" %*\r\n", Token);

        var result = await _runner.RunAsync(shim, _directory, Arguments, Token);

        result.Started.Should().BeTrue();
        Lines(result.StandardOutput).Should().Equal(Arguments);
    }

    [Fact]
    public async Task RunAsync_Should_ReportNotStarted_When_ExecutableIsMissing()
    {
        var result = await _runner.RunAsync(Path.Combine(_directory, "missing-gh"), _directory, ["--version"], Token);

        result.Started.Should().BeFalse();
    }

    public void Dispose() => TestDirectory.Delete(_directory);

    private static List<string> Lines(string output) =>
    [
        .. output.Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(line => JsonDocument.Parse(line).RootElement.GetString()!)
    ];
}
