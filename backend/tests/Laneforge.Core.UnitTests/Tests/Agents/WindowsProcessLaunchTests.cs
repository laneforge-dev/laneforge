using System.Text.Json;

namespace Laneforge.Core.UnitTests.Tests.Agents;

public sealed class WindowsProcessLaunchTests : IDisposable
{
    private static readonly string[] Arguments =
    [
        "plain",
        "with space",
        "say \"hi\" there",
        @"C:\a b\",
        @"a\""b",
        @"a\\b\",
        "%PATH%",
        "100%",
        "a & b | c ^ <x> (y)",
        "!bang!",
        ""
    ];

    private readonly string _directory = Directory.CreateTempSubdirectory("laneforge-launch-").FullName;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Start_Should_PassArgumentsUnchanged_When_TargetIsExe()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Windows launcher only.");

        var received = await RunAsync(FakeAgentExecutables.Arguments);

        received.Should().Equal(Arguments);
    }

    [Fact]
    public async Task Start_Should_PassArgumentsUnchanged_When_TargetIsCmdShim()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Windows launcher only.");
        var shim = Path.Combine(_directory, "fake args.cmd");
        await File.WriteAllTextAsync(shim, $"@\"{FakeAgentExecutables.Arguments}\" %*\r\n", Token);

        var received = await RunAsync(shim);

        received.Should().Equal(Arguments);
    }

    public void Dispose() => TestDirectory.Delete(_directory);

    private async Task<List<string>> RunAsync(string executable)
    {
        var launcher = TestPlatform.Launcher;
        var startInfo = launcher.CreateStartInfo(executable, _directory, Arguments);
        using var process = launcher.Start(startInfo)!;
        process.StandardInput.Close();
        var output = await process.StandardOutput.ReadToEndAsync(Token);
        await process.WaitForExitAsync(Token);

        process.ExitCode.Should().Be(0);
        return
        [
            .. output.Split('\n', StringSplitOptions.RemoveEmptyEntries)
                .Select(line => JsonDocument.Parse(line).RootElement.GetString()!)
        ];
    }
}
