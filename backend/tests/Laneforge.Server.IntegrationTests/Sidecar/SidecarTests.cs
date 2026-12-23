using System.Text.Json;
using Laneforge.Contracts.Discovery;
using Laneforge.Contracts.Json;
using Laneforge.Server.Sidecar;
using Laneforge.Testing.Hosting;

namespace Laneforge.Server.IntegrationTests.Sidecar;

public sealed class SidecarTests
{
    [Fact]
    public async Task Handshake_line_contains_the_port()
    {
        await using var server = new ServerHarness();
        await server.InitializeAsync();
        using var output = new StringWriter();

        SidecarHandshake.Write(server.Application, output);

        output.ToString().Trim().Should().Be($$"""{"port":{{server.BaseAddress.Port}}}""");
    }

    [Fact]
    public async Task Discovery_file_is_private_contains_the_cli_token_and_is_removed_on_shutdown()
    {
        var server = new ServerHarness();
        await server.InitializeAsync();
        var path = Path.Combine(server.DataRoot, "discovery.json");

        var contents = JsonSerializer.Deserialize(await File.ReadAllTextAsync(path, TestContext.Current.CancellationToken), ContractsJsonContext.Default.DiscoveryFileContents)!;
        contents.Should().Be(new DiscoveryFileContents(server.BaseAddress.Port, server.CliToken, Environment.ProcessId));
        if (!OperatingSystem.IsWindows())
        {
            File.GetUnixFileMode(path).Should().Be(UnixFileMode.UserRead | UnixFileMode.UserWrite);
        }

        await server.Application.StopAsync(TestContext.Current.CancellationToken);

        File.Exists(path).Should().BeFalse();
        await server.DisposeAsync();
    }
}
