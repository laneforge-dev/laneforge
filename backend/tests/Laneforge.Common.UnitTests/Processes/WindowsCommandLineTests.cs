using System.Text;
using Laneforge.Common.Abstraction.Processes;
using Laneforge.Common.Processes;
using Laneforge.Common.Processes.Windows;
using Laneforge.Testing.Agents;
using Laneforge.Testing.Files;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Common.UnitTests.Processes;

public sealed class WindowsCommandLineTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("laneforge cmd ").FullName;

    public static TheoryData<string> Arguments =>
    [
        "plain",
        "",
        "two words",
        "quote \" inside",
        "trailing \\",
        "\\\\server\\share",
        "a & b | c > d < e ^ f",
        "%PATH% 100%",
        "!value!",
        "(x) ; , =",
        "ümlaut"
    ];

    [Theory]
    [InlineData("claude.cmd", true)]
    [InlineData("claude.BAT", true)]
    [InlineData("claude.exe", false)]
    [InlineData("claude", false)]
    public void Only_scripts_need_the_command_shell(string path, bool expected) =>
        WindowsCommandLine.RequiresCommandShell(path).Should().Be(expected);

    [Fact]
    public void Line_breaks_become_spaces_and_nul_is_rejected()
    {
        WindowsCommandLine.Quote("a\r\nb\nc").Should().Be("\"a b c\"");
        ((Action)(() => WindowsCommandLine.Quote("a\0b"))).Should().Throw<ArgumentException>();
    }

    [Theory]
    [MemberData(nameof(Arguments))]
    public async Task Arguments_arrive_unchanged_through_exe_and_cmd(string argument)
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Windows only");
        var script = Path.Combine(_root, "run args.cmd");
        await File.WriteAllTextAsync(script, $"@\"{FakeAgentExecutables.Arguments}\" %*\r\n", TestContext.Current.CancellationToken);

        var direct = await RunAsync(FakeAgentExecutables.Arguments, argument);

        direct.Should().StartWith("\"first\"\n").And.EndWith("\"last\"\n");
        (await RunAsync(script, argument)).Should().Be(direct);
    }

    public void Dispose() => TestDirectory.Delete(_root);

    private static async Task<string> RunAsync(string executable, string argument)
    {
        using var provider = new ServiceCollection()
            .AddSingleton<IConfiguration>(new ConfigurationBuilder().Build())
            .AddLogging()
            .AddCommon()
            .BuildServiceProvider();
        using var result = await provider.GetRequiredService<IProcessRunner>().RunAsync(
            new ProcessRequest(executable, ["first", argument, "last"]),
            TestContext.Current.CancellationToken);
        result.ExitCode.Should().Be(0);
        return Encoding.UTF8.GetString(result.Output.WrittenSpan);
    }
}
