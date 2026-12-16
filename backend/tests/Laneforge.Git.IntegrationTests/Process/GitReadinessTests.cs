namespace Laneforge.Git.IntegrationTests.Process;

public sealed class GitReadinessTests : GitTestBase
{
    [Fact]
    public async Task Found_with_version()
    {
        var installation = await Git.InspectAsync(Token);

        installation.Readiness.Should().Be(GitReadiness.Ready);
        installation.Version.Should().BeGreaterThanOrEqualTo(new Version(2, 38));
        installation.ExecutablePath.Should().NotBeNull();
    }

    [Fact]
    public async Task Old_git_is_too_old()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        var script = Path.Combine(Repository.RootPath, "old-git");
        File.WriteAllText(script, "#!/bin/sh\necho 'git version 2.37.0'\n");
        File.SetUnixFileMode(script, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        using var harness = GitHarness.WithGitExecutable(script);

        var installation = await harness.Git.InspectAsync(Token);

        installation.Readiness.Should().Be(GitReadiness.TooOld);
        installation.Version.Should().Be(new Version(2, 37, 0));
        installation.Message.Text.Should().Contain("2.38");
    }

    [Fact]
    public async Task Configured_path_wins()
    {
        var real = (await Git.InspectAsync(Token)).ExecutablePath!;
        using var harness = GitHarness.WithGitExecutable(real);

        (await harness.Git.InspectAsync(Token)).ExecutablePath.Should().Be(real);
    }
}
