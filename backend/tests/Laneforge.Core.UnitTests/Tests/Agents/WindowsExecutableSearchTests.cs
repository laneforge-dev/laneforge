using Laneforge.Core.Agents.Common.ExecutableSearch;

namespace Laneforge.Core.UnitTests.Tests.Agents;

public sealed class WindowsExecutableSearchTests
{
    private const string Home = @"C:\Users\dev";
    private const string AppData = @"C:\Users\dev\AppData\Roaming";
    private const string LocalAppData = @"C:\Users\dev\AppData\Local";

    [Fact]
    public void Find_Should_PreferExeInLaterFolder_When_EarlierFolderHasCmdShim()
    {
        var search = CreateSearch(
            @"C:\tools;C:\bin",
            @"C:\tools\claude.cmd",
            @"C:\bin\claude.exe");

        search.Find("claude").Should().Be(@"C:\bin\claude.exe");
    }

    [Fact]
    public void Find_Should_ReturnCmdShim_When_NoExeExists()
    {
        var search = CreateSearch(@"C:\tools", @"C:\tools\codex.cmd");

        search.Find("codex").Should().Be(@"C:\tools\codex.cmd");
    }

    [Fact]
    public void Find_Should_IgnoreExtensionlessShellShim_When_NpmLeavesOne()
    {
        var search = CreateSearch(AppData + @"\npm", AppData + @"\npm\claude");

        search.Find("claude").Should().BeNull();
    }

    [Theory]
    [InlineData(Home + @"\.local\bin\claude.exe")]
    [InlineData(Home + @"\.claude\local\claude.exe")]
    [InlineData(AppData + @"\npm\claude.exe")]
    [InlineData(LocalAppData + @"\Microsoft\WinGet\Links\claude.exe")]
    public void Find_Should_SearchKnownFolders_When_PathMissesExecutable(string installedPath)
    {
        var search = CreateSearch(@"C:\Windows\System32", installedPath);

        search.Find("claude").Should().Be(installedPath);
    }

    [Fact]
    public void Find_Should_SkipNonLaunchableExtensions_When_PathExtListsScripts()
    {
        var search = CreateSearch(
            @"C:\tools",
            [@"C:\tools\codex.ps1", @"C:\tools\codex.bat"],
            pathExt: ".PS1;.BAT;.EXE");

        search.Find("codex").Should().Be(@"C:\tools\codex.bat");
    }

    [Fact]
    public void Find_Should_HandleQuotedAndTrailingSeparatorFolders_When_PathIsMessy()
    {
        var search = CreateSearch("\"C:\\Program Files\\GitHub CLI\\\";;", @"C:\Program Files\GitHub CLI\gh.exe");

        search.Find("gh").Should().Be(@"C:\Program Files\GitHub CLI\gh.exe");
    }

    [Fact]
    public void Find_Should_LookUpExactName_When_ExtensionIsGiven()
    {
        var search = CreateSearch(@"C:\tools", @"C:\tools\claude.cmd", @"C:\tools\claude.exe");

        search.Find("claude.cmd").Should().Be(@"C:\tools\claude.cmd");
    }

    private static WindowsExecutableSearch CreateSearch(string path, params string[] files) =>
        CreateSearch(path, files, null);

    private static WindowsExecutableSearch CreateSearch(string path, string[] files, string? pathExt)
    {
        var variables = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
        {
            ["PATH"] = path,
            ["PATHEXT"] = pathExt ?? ".COM;.EXE;.BAT;.CMD;.VBS;.JS",
            ["USERPROFILE"] = Home,
            ["APPDATA"] = AppData,
            ["LOCALAPPDATA"] = LocalAppData
        };
        var existing = new HashSet<string>(files, StringComparer.OrdinalIgnoreCase);
        return new WindowsExecutableSearch(name => variables.GetValueOrDefault(name), existing.Contains);
    }
}
