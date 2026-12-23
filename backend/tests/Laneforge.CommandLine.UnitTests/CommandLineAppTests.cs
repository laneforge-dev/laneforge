namespace Laneforge.CommandLine.UnitTests;

public sealed class CommandLineAppTests : IDisposable
{
    private readonly StringWriter _output = new();
    private readonly StringWriter _error = new();
    private readonly List<string[]> _runs = [];

    [Fact]
    public async Task A_command_returns_its_exit_code()
    {
        var exitCode = await CommandLineApp.RunAsync(["report", "X"], Streams(), Run(3));

        exitCode.Should().Be(3);
        _runs.Should().ContainSingle();
        _error.ToString().Should().BeEmpty();
    }

    [Fact]
    public async Task A_missing_command_prints_help_and_returns_usage()
    {
        var exitCode = await CommandLineApp.RunAsync([], Streams(), Run(CommandLineApp.NoCommand));

        exitCode.Should().Be(CommandExitCodes.Usage);
        _error.ToString().Should().StartWith("Required command was not provided.");
        _runs.Should().HaveCount(2);
        _runs[1].Should().Equal("--help");
    }

    [Fact]
    public async Task An_unknown_command_is_named_in_the_error()
    {
        var exitCode = await CommandLineApp.RunAsync(["bogus"], Streams(), Run(CommandLineApp.NoCommand));

        exitCode.Should().Be(CommandExitCodes.Usage);
        _error.ToString().Should().Contain("Unrecognized command or argument 'bogus'.");
    }

    public void Dispose()
    {
        Environment.ExitCode = 0;
        _output.Dispose();
        _error.Dispose();
    }

    private TerminalStreams Streams() => new(_output, _error, Stream.Null, Stream.Null, Stream.Null);

    private Func<string[], Task> Run(int exitCode) => arguments =>
    {
        _runs.Add(arguments);
        Environment.ExitCode = _runs.Count == 1 ? exitCode : 0;
        return Task.CompletedTask;
    };
}
