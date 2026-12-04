using Laneforge.Core.Agents.Common.ProcessLaunch;

namespace Laneforge.Core.UnitTests.Tests.Agents;

public sealed class WindowsAgentProcessLauncherTests
{
    private const string CommandShell = @"C:\Windows\System32\cmd.exe";
    private readonly WindowsAgentProcessLauncher _launcher = new(CommandShell);

    [Fact]
    public void CreateStartInfo_Should_StartExecutableDirectly_When_TargetIsExe()
    {
        var startInfo = _launcher.CreateStartInfo(@"C:\bin\claude.exe", @"C:\work", ["-p", "--verbose"]);

        startInfo.FileName.Should().Be(@"C:\bin\claude.exe");
        startInfo.ArgumentList.Should().Equal("-p", "--verbose");
        startInfo.WorkingDirectory.Should().Be(@"C:\work");
        startInfo.UseShellExecute.Should().BeFalse();
    }

    [Fact]
    public void CreateStartInfo_Should_WrapInCommandShell_When_TargetIsCmdShim()
    {
        var startInfo = _launcher.CreateStartInfo(
            @"C:\Users\dev\AppData\Roaming\npm\codex.CMD",
            null,
            ["app-server", "--flag=a & b"]);

        startInfo.FileName.Should().Be(CommandShell);
        startInfo.ArgumentList.Should().BeEmpty();
        startInfo.Arguments.Should().Be(
            "/d /v:off /s /c \"\"C:\\Users\\dev\\AppData\\Roaming\\npm\\codex.CMD\" \"app-server\" \"--flag=a & b\"\"");
        startInfo.RedirectStandardInput.Should().BeTrue();
    }

    [Fact]
    public void Quote_Should_DoubleTrailingBackslashes_When_ArgumentEndsWithBackslash() =>
        WindowsCommandLine.Quote(@"C:\work\").Should().Be("\"C:\\work\\\\\"");

    [Fact]
    public void Quote_Should_ReplaceLineBreaksWithSpaces_When_ArgumentIsMultiline() =>
        WindowsCommandLine.Quote("first\r\nsecond\nthird").Should().Be("\"first second third\"");

    [Theory]
    [InlineData("say \"hi\"", "\"say \"\"hi\"\"\"")]
    [InlineData(@"a\""b", @"""a\\""""b""")]
    [InlineData("%PATH%", "\"%%cd:~,%PATH%%cd:~,%\"")]
    [InlineData("a & b | c ^ <x>", "\"a & b | c ^ <x>\"")]
    public void Quote_Should_EscapeForCommandShell_When_ArgumentHasSpecialCharacters(string argument, string expected) =>
        WindowsCommandLine.Quote(argument).Should().Be(expected);

    [Fact]
    public void Quote_Should_Reject_When_ArgumentContainsNul()
    {
        var act = () => WindowsCommandLine.Quote("nul\0char");

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void CreateStartInfo_Should_HideConsoleWindow_When_TargetIsExe() =>
        _launcher.CreateStartInfo(@"C:\bin\gh.exe", null, []).CreateNoWindow.Should().BeTrue();

    [Fact]
    public void CreateStartInfo_Should_HideConsoleWindow_When_TargetIsCmdShim() =>
        _launcher.CreateStartInfo(@"C:\bin\gh.cmd", null, []).CreateNoWindow.Should().BeTrue();

    [Theory]
    [InlineData(@"C:\tools\claude.cmd", true)]
    [InlineData(@"C:\tools\claude.BAT", true)]
    [InlineData(@"C:\tools\claude.exe", false)]
    [InlineData(@"C:\tools\claude", false)]
    public void RequiresCommandShell_Should_DetectBatchScripts(string path, bool expected) =>
        WindowsCommandLine.RequiresCommandShell(path).Should().Be(expected);
}
