using Laneforge.Migrations.Ef;
using Laneforge.Migrations.IntegrationTests.Support;

namespace Laneforge.Migrations.IntegrationTests.Check;

public sealed class CheckCommandTests : IDisposable
{
    private readonly RecordingDotnetEf _ef = new();
    private readonly ToolHarness _tool;

    public CheckCommandTests() => _tool = MigrationsHarness.Create(_ef);

    [Fact]
    public async Task An_unchanged_model_passes_and_prints_the_ef_output()
    {
        _ef.On("migrations has-pending-model-changes", new DotnetEfResult(0, "No changes have been made to the model since the last migration.\n", ""));

        var result = await _tool.RunAsync("check");

        result.ExitCode.Should().Be(0);
        result.Output.Should().Be("No changes have been made to the model since the last migration.\n");
        _ef.Calls.Should().ContainSingle().Which.Should().Equal("migrations", "has-pending-model-changes");
    }

    [Fact]
    public async Task Pending_model_changes_return_the_ef_exit_code_and_error()
    {
        _ef.On("migrations has-pending-model-changes", new DotnetEfResult(1, "", "Changes have been made to the model since the last migration.\n"));

        var result = await _tool.RunAsync("check");

        result.ExitCode.Should().Be(1);
        result.Error.Should().Be("Changes have been made to the model since the last migration.\n");
    }

    public void Dispose() => _tool.Dispose();
}
