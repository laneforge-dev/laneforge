using System.Diagnostics;
using System.Net.Http.Headers;
using System.Text.Json;
using Laneforge.Host.Common.Infrastructure.Security;

namespace Laneforge.Host.IntegrationTests.Tests.Sidecar;

public sealed class SidecarProcessTests
{
    private const string ProcessToken = "process-test-token";

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task HostProcess_Should_PrintPortHandshakeServeAndExit_When_StandardInputCloses()
    {
        var rootPath = Path.Combine(Path.GetTempPath(), "laneforge-tests", Guid.NewGuid().ToString("N"));
        var startInfo = new ProcessStartInfo(Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "Laneforge.Host.exe" : "Laneforge.Host"))
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };
        startInfo.Environment[SidecarToken.ConfigurationKey] = ProcessToken;
        startInfo.Environment["StoreOptions__DatabasePath"] = Path.Combine(rootPath, "laneforge.db");

        using var process = Process.Start(startInfo)!;
        var standardError = process.StandardError.ReadToEndAsync(Token);
        try
        {
            var handshake = await process.StandardOutput.ReadLineAsync(Token).AsTask().WaitAsync(TimeSpan.FromSeconds(15), Token);
            using var document = JsonDocument.Parse(handshake!);
            var port = document.RootElement.GetProperty("port").GetInt32();

            using var client = new HttpClient { BaseAddress = new Uri($"http://127.0.0.1:{port}") };
            using var unauthorized = await client.GetAsync(ApiRoutes.Health.Status, Token);
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", ProcessToken);
            using var healthy = await client.GetAsync(ApiRoutes.Health.Status, Token);

            process.StandardInput.Close();
            await process.WaitForExitAsync(Token).WaitAsync(TimeSpan.FromSeconds(10), Token);

            document.RootElement.EnumerateObject().Select(property => property.Name).Should().Equal("port");
            unauthorized.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
            healthy.StatusCode.Should().Be(HttpStatusCode.OK);
            process.ExitCode.Should().Be(0);
            (await standardError).Should().Contain("Standard input closed");
        }
        finally
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }

            if (Directory.Exists(rootPath))
            {
                Directory.Delete(rootPath, recursive: true);
            }
        }
    }
}
