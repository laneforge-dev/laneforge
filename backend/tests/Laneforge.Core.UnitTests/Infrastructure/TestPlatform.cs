using Laneforge.Core.Abstraction.Agents;
using Laneforge.Core.Abstraction.FileSystem;
using Laneforge.Core.Agents.Common;
using Laneforge.Core.Agents.Common.ExecutableSearch;
using Laneforge.Core.Agents.Common.ProcessLaunch;
using Laneforge.Core.Common.FileSystem;
using Laneforge.Core.Git.Platform;

namespace Laneforge.Core.UnitTests.Infrastructure;

internal static class TestPlatform
{
    public static IPathRules PathRules => OperatingSystem.IsWindows() ? new WindowsPathRules() : new UnixPathRules();

    public static IGitPlatformProfile GitProfile =>
        OperatingSystem.IsWindows() ? new WindowsGitPlatformProfile() : new UnixGitPlatformProfile();

    public static IAgentProcessLauncher Launcher { get; } =
        OperatingSystem.IsWindows() ? new WindowsAgentProcessLauncher() : new UnixAgentProcessLauncher();

    public static IExecutableSearch ExecutableSearch =>
        OperatingSystem.IsWindows() ? new WindowsExecutableSearch() : new UnixExecutableSearch();

    public static GitCommandRunner GitRunner() => new(GitProfile);

    public static GitRepositoryReader GitReader(IGitCommandRunner? git = null) => new(git ?? GitRunner(), PathRules);

    public static GitWorktreeManager WorktreeManager(IGitCommandRunner? git = null) =>
        new(git ?? GitRunner(), GitProfile, PathRules);

    public static AgentExecutableLocator Locator(AgentExecutableSettings? settings = null) =>
        new(settings ?? new AgentExecutableSettings(), ExecutableSearch);
}
