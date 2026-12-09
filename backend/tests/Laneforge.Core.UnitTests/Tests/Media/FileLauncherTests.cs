using Laneforge.Core.Media.Launching;

namespace Laneforge.Core.UnitTests.Tests.Media;

public sealed class FileLauncherTests
{
    [Fact]
    public void CreateOpen_Should_ShellOpenFile_When_RunningOnWindows()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Windows launcher.");
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        var startInfo = WindowsFileLauncher.CreateOpen(@"C:\work\report.pdf");

        startInfo.FileName.Should().Be(@"C:\work\report.pdf");
        startInfo.UseShellExecute.Should().BeTrue();
    }

    [Fact]
    public void CreateReveal_Should_SelectFileInExplorer_When_RunningOnWindows()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Windows launcher.");
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        var startInfo = WindowsFileLauncher.CreateReveal(@"C:\work\my report.pdf");

        Path.GetFileName(startInfo.FileName).Should().Be("explorer.exe");
        startInfo.Arguments.Should().Be("/select,\"C:\\work\\my report.pdf\"");
        startInfo.UseShellExecute.Should().BeFalse();
        startInfo.CreateNoWindow.Should().BeTrue();
    }

    [Fact]
    public void CreateOpenAndReveal_Should_UseOpenCommand_When_RunningOnMacOs()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "macOS launcher.");
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        var open = MacFileLauncher.CreateOpen("/work/report.pdf");
        var reveal = MacFileLauncher.CreateReveal("/work/report.pdf");

        open.FileName.Should().Be("open");
        open.ArgumentList.Should().Equal("/work/report.pdf");
        reveal.ArgumentList.Should().Equal("-R", "/work/report.pdf");
        reveal.UseShellExecute.Should().BeFalse();
    }
}
