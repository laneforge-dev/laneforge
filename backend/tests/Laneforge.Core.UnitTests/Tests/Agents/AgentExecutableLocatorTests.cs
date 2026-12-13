using System.Diagnostics;
using Laneforge.Core.Agents.Common;
using Laneforge.Core.Agents.Common.ExecutableSearch;
using Laneforge.Core.Agents.Exceptions;

namespace Laneforge.Core.UnitTests.Tests.Agents;

public sealed class AgentExecutableLocatorTests
{
    [Fact]
    public void Resolve_Should_PreferStoredSetting_When_SettingAndOptionAreSet()
    {
        var settings = new AgentExecutableSettings();
        settings.SetPath("claude", FakeAgentExecutables.Claude);

        TestPlatform.Locator(settings).Resolve("claude", "/nonexistent/claude").Should().Be(FakeAgentExecutables.Claude);
    }

    [Fact]
    public void Resolve_Should_Throw_When_StoredSettingPointsNowhere()
    {
        var settings = new AgentExecutableSettings();
        settings.SetPath("codex", "/nonexistent/codex");

        var act = () => TestPlatform.Locator(settings).Resolve("codex", FakeAgentExecutables.Codex);

        act.Should().Throw<AgentExecutableNotFoundException>();
    }

    [Fact]
    public void TryResolve_Should_ReturnNull_When_ExplicitPathPointsNowhere()
    {
        var settings = new AgentExecutableSettings();

        TestPlatform.Locator(settings).TryResolve("codex", "/nonexistent/codex").Should().BeNull();
    }

    [Fact]
    public void TryResolve_Should_ReturnStoredPath_When_FileExists()
    {
        var settings = new AgentExecutableSettings();
        settings.SetPath("codex", FakeAgentExecutables.Codex);

        TestPlatform.Locator(settings).TryResolve("codex", null).Should().Be(FakeAgentExecutables.Codex);
    }

    [Fact]
    public void Resolve_Should_UseOption_When_SettingIsCleared()
    {
        var settings = new AgentExecutableSettings();
        settings.SetPath("claude", "/nonexistent/claude");
        settings.SetPath("claude", null);

        TestPlatform.Locator(settings).Resolve("claude", FakeAgentExecutables.Claude).Should().Be(FakeAgentExecutables.Claude);
    }

    [Fact]
    public void KnownApplicationPaths_Should_Include_SystemAndUserChatGptCodexBundles_OnMacOs()
    {
        var paths = UnixExecutableSearch.KnownApplicationPaths("codex", "/Users/test");

        if (OperatingSystem.IsMacOS())
        {
            paths.Should().Equal(
                "/Applications/ChatGPT.app/Contents/Resources/codex-cli/CodexCLI.app/Contents/MacOS/codex",
                "/Users/test/Applications/ChatGPT.app/Contents/Resources/codex-cli/CodexCLI.app/Contents/MacOS/codex");
        }
        else
        {
            paths.Should().BeEmpty();
        }
    }

    [Fact]
    public void FindThroughLoginShell_Should_DrainStandardOutputAndError_When_BothPipesFill()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        var executable = CreateShell("printf '/bin/sh\\n'; i=0; while [ $i -lt 10000 ]; do echo error-line >&2; i=$((i + 1)); done");
        try
        {
            UnixExecutableSearch.FindThroughLoginShell("ignored", executable, TimeSpan.FromSeconds(5)).Should().Be("/bin/sh");
        }
        finally
        {
            File.Delete(executable);
        }
    }

    [Fact]
    public void FindThroughLoginShell_Should_ReturnWithinTimeout_When_ShellDoesNotExit()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        var executable = CreateShell("sleep 10");
        try
        {
            var stopwatch = Stopwatch.StartNew();

            UnixExecutableSearch.FindThroughLoginShell("ignored", executable, TimeSpan.FromMilliseconds(100)).Should().BeNull();

            stopwatch.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(2));
        }
        finally
        {
            File.Delete(executable);
        }
    }

    private static string CreateShell(string body)
    {
        var path = Path.Combine(Path.GetTempPath(), $"laneforge-shell-{Guid.NewGuid():N}.sh");
        File.WriteAllText(path, $"#!/bin/sh\n{body}\n");
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }

        return path;
    }
}
