using System.Text.Json;

namespace Laneforge.Cli.IntegrationTests;

public sealed class CodexHookTrustCommandTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), $"laneforge-codex-hooks-{Guid.NewGuid():N}");

    [Fact]
    public async Task TrustHooks_Should_TrustOnlyUntrustedAndModifiedLaneforgeHooks()
    {
        var requestFile = Path.Combine(_directory, "trust.json");

        var result = await RunAsync("trust-hooks", requestFile);

        result.ExitCode.Should().Be(0);
        result.Error.Should().BeEmpty();
        using var request = JsonDocument.Parse(await File.ReadAllTextAsync(requestFile, TestContext.Current.CancellationToken));
        var root = request.RootElement;
        root.GetProperty("method").GetString().Should().Be("config/batchWrite");
        root.GetProperty("params").GetProperty("reloadUserConfig").GetBoolean().Should().BeTrue();
        var edit = root.GetProperty("params").GetProperty("edits").EnumerateArray().Should().ContainSingle().Subject;
        edit.GetProperty("keyPath").GetString().Should().Be("hooks.state");
        edit.GetProperty("mergeStrategy").GetString().Should().Be("upsert");
        var values = edit.GetProperty("value");
        values.EnumerateObject().Select(property => property.Name).Should().BeEquivalentTo(
            "laneforge@laneforge:hooks/hooks.json:session_start:0:0",
            "laneforge@laneforge:hooks/hooks.json:stop:0:0");
        values.GetProperty("laneforge@laneforge:hooks/hooks.json:session_start:0:0")
            .GetProperty("trusted_hash").GetString().Should().Be("sha256:start/sha256:content");
        values.GetProperty("laneforge@laneforge:hooks/hooks.json:stop:0:0")
            .GetProperty("trusted_hash").GetString().Should().Be("sha256:stop/sha256:content");
    }

    [Fact]
    public async Task UntrustHooks_Should_RemoveOnlyLaneforgeHookStateEntries()
    {
        var requestFile = Path.Combine(_directory, "untrust.json");

        var result = await RunAsync("untrust-hooks", requestFile);

        result.ExitCode.Should().Be(0);
        result.Error.Should().BeEmpty();
        using var request = JsonDocument.Parse(await File.ReadAllTextAsync(requestFile, TestContext.Current.CancellationToken));
        var edits = request.RootElement.GetProperty("params").GetProperty("edits").EnumerateArray().ToArray();
        edits.Should().HaveCount(3);
        edits.Should().OnlyContain(edit => edit.GetProperty("keyPath").GetString()!.StartsWith("hooks.state.\"laneforge@laneforge:", StringComparison.Ordinal));
        edits.Should().OnlyContain(edit => edit.GetProperty("value").ValueKind == JsonValueKind.Null);
        edits.Should().OnlyContain(edit => edit.GetProperty("mergeStrategy").GetString() == "replace");
    }

    [Fact]
    public async Task TrustHooks_Should_Fail_WhenHooksListFails()
    {
        Directory.CreateDirectory(_directory);

        var result = await CliTest.RunAsync(
            ["codex", "trust-hooks", FakeAgentExecutables.Codex, _directory],
            new Dictionary<string, string?> { ["FAKE_CODEX_HOOKS_FAIL"] = "1" });

        result.ExitCode.Should().Be(1);
        result.Error.Should().Contain("Codex hook trust failed: hooks unavailable");
    }

    public void Dispose() => TestDirectory.Delete(_directory);

    private async Task<CliResult> RunAsync(string command, string requestFile)
    {
        Directory.CreateDirectory(_directory);
        return await CliTest.RunAsync(
            ["codex", command, FakeAgentExecutables.Codex, _directory],
            new Dictionary<string, string?> { ["FAKE_CODEX_REQUEST_FILE"] = requestFile });
    }
}
