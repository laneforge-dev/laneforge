using System.Runtime.Versioning;
using Laneforge.Common.Executables.Unix;
using Laneforge.Testing.Environment;
using Laneforge.Testing.Fakes;
using Laneforge.Testing.Files;

namespace Laneforge.Common.UnitTests.Executables;

[UnsupportedOSPlatform("windows")]
public sealed class UnixLoginShellPathTests : IDisposable
{
    private const string Shell = "/bin/zsh";
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "laneforge-tests", Guid.NewGuid().ToString("N"));
    private readonly FakeProcessRunner _processes = new();
    private readonly UnixLoginShellPath _loginShell;

    public UnixLoginShellPathTests() =>
        _loginShell = new UnixLoginShellPath(new TestUserEnvironment(_directory).With("SHELL", Shell), _processes);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task The_path_is_the_last_line_and_is_read_once()
    {
        Answer(new FakeProcessScript(0, ["Welcome", "", "/opt/bin:/usr/bin"]));

        (await ReadAsync()).Should().Be("/opt/bin:/usr/bin");
        (await ReadAsync()).Should().Be("/opt/bin:/usr/bin");

        _processes.Requests.Should().ContainSingle().Which.Timeout.Should().Be(TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task A_failure_is_not_kept()
    {
        Answer(new FakeProcessScript(1, []));
        (await ReadAsync()).Should().BeNull();

        Answer(new FakeProcessScript(0, ["/opt/bin"]));
        (await ReadAsync()).Should().Be("/opt/bin");
    }

    [Fact]
    public async Task A_cancelled_read_is_not_kept()
    {
        Answer(new FakeProcessScript(0, ["/opt/bin"]));
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        var act = () => _loginShell.GetAsync(TimeSpan.FromSeconds(5), cancelled.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
        (await ReadAsync()).Should().Be("/opt/bin");
    }

    public void Dispose() => TestDirectory.Delete(_directory);

    private Task<string?> ReadAsync() => _loginShell.GetAsync(TimeSpan.FromSeconds(5), Token);

    private void Answer(FakeProcessScript script) => _processes.On(Shell, static arguments => arguments[0] == "-lc", script);
}
