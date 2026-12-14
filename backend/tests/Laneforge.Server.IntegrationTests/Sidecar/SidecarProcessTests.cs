using System.Diagnostics;
using System.Text.Json;
using Laneforge.Common.Paths;
using Laneforge.Server.Security;
using Laneforge.Testing.Async;
using Laneforge.Testing.Files;

namespace Laneforge.Server.IntegrationTests.Sidecar;

public sealed class SidecarProcessTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "laneforge-tests", "sidecar-" + Guid.NewGuid().ToString("N"));

    [Fact]
    public async Task Server_process_writes_handshake_and_exits_when_stdin_closes()
    {
        Directory.CreateDirectory(_root);
        using var process = Start();
        var cancellation = TestContext.Current.CancellationToken;

        var line = await process.StandardOutput.ReadLineAsync(cancellation).AsTask().WaitAsync(TestTimeouts.Long, cancellation);

        line.Should().NotBeNull();
        using (var handshake = JsonDocument.Parse(line!))
        {
            handshake.RootElement.GetProperty("port").GetInt32().Should().BePositive();
        }

        process.StandardInput.Close();
        await process.WaitForExitAsync(cancellation).WaitAsync(TestTimeouts.Long, cancellation);

        process.HasExited.Should().BeTrue();
    }

    public void Dispose()
    {
        try
        {
            TestDirectory.Delete(_root);
        }
        catch (IOException)
        {
        }
    }

    private Process Start()
    {
        var startInfo = new ProcessStartInfo("dotnet")
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            WorkingDirectory = _root
        };
        startInfo.ArgumentList.Add(Path.Combine(AppContext.BaseDirectory, "Laneforge.Server.dll"));
        startInfo.Environment[LaneforgeEnvironment.DataDirectory] = Path.Combine(_root, "data");
        startInfo.Environment[LaneforgeEnvironment.DiscoveryFile] = Path.Combine(_root, "discovery.json");
        startInfo.Environment[ClientTokens.UiTokenVariable] = "sidecar-test-token";
        startInfo.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";
        var process = Process.Start(startInfo)!;
        process.ErrorDataReceived += static (_, _) => { };
        process.BeginErrorReadLine();
        return process;
    }
}
