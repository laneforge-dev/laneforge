using System.Diagnostics;
using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Laneforge.Common.Paths;
using Laneforge.Server.Security;
using Laneforge.Testing.Agents;
using Laneforge.Testing.Async;
using Laneforge.Testing.Files;

namespace Laneforge.Server.IntegrationTests.Sidecar;

public sealed class SidecarProcessTests : IDisposable
{
    private const string Token = "sidecar-test-token";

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

    [Fact]
    public async Task Server_starts_when_registered_folders_are_gone()
    {
        var cancellation = TestContext.Current.CancellationToken;
        Directory.CreateDirectory(_root);
        var removed = await CreateRepositoryAsync("removed", cancellation);
        var kept = await CreateRepositoryAsync("kept", cancellation);
        Guid removedId;
        Guid keptId;
        Guid laneId;
        string worktree;
        using (var first = Start())
        {
            using var client = await ConnectAsync(first, cancellation);
            removedId = await RegisterAsync(client, removed, cancellation);
            keptId = await RegisterAsync(client, kept, cancellation);
            using var lane = await PostAsync(client, $"/api/repos/{keptId}/lanes", new { name = "feature" }, cancellation);
            laneId = lane.RootElement.GetProperty("id").GetGuid();
            worktree = lane.RootElement.GetProperty("worktreePath").GetString()!;
            await StopAsync(first, cancellation);
        }

        TestDirectory.Delete(removed);
        TestDirectory.Delete(worktree);

        using var second = Start();
        using var restarted = await ConnectAsync(second, cancellation);
        using var removedRadar = await GetAsync(restarted, $"/api/repos/{removedId}/radar", cancellation);
        using var keptRadar = await GetAsync(restarted, $"/api/repos/{keptId}/radar", cancellation);
        await StopAsync(second, cancellation);

        removedRadar.RootElement.GetProperty("error").GetProperty("text").GetString().Should().Contain("removed");
        keptRadar.RootElement.GetProperty("error").ValueKind.Should().Be(JsonValueKind.Null);
        keptRadar.RootElement.GetProperty("lanes").EnumerateArray()
            .Single(item => item.GetProperty("id").GetGuid() == laneId)
            .GetProperty("error").GetProperty("text").GetString().Should().Contain("feature");
    }

    [Fact]
    public async Task Interrupt_command_exits_without_starting_a_server()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        var cancellation = TestContext.Current.CancellationToken;
        Directory.CreateDirectory(_root);
        using var target = Process.Start(new ProcessStartInfo(FakeAgentExecutables.Arguments, ["--sleep", "60000"]) { UseShellExecute = false, CreateNoWindow = true })!;
        await Task.Delay(500, cancellation);
        using var helper = Start("__interrupt", target.Id.ToString(CultureInfo.InvariantCulture));

        await helper.WaitForExitAsync(cancellation).WaitAsync(TestTimeouts.Long, cancellation);
        target.Kill();

        helper.ExitCode.Should().Be(0);
        (await helper.StandardOutput.ReadToEndAsync(cancellation)).Should().BeEmpty();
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

    private Process Start(params string[] arguments)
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
        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        startInfo.Environment[LaneforgeEnvironment.DataDirectory] = Path.Combine(_root, "data");
        startInfo.Environment[LaneforgeEnvironment.DiscoveryFile] = Path.Combine(_root, "discovery.json");
        startInfo.Environment[ClientTokens.UiTokenVariable] = Token;
        startInfo.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";
        var process = Process.Start(startInfo)!;
        process.ErrorDataReceived += static (_, _) => { };
        process.BeginErrorReadLine();
        return process;
    }

    private async Task<string> CreateRepositoryAsync(string name, CancellationToken cancellationToken)
    {
        var path = Path.Combine(_root, name);
        Directory.CreateDirectory(path);
        await RunGitAsync(path, ["init", "-q", "-b", "main"], cancellationToken);
        await RunGitAsync(path, ["-c", "user.name=Test", "-c", "user.email=test@laneforge.invalid", "commit", "-q", "--allow-empty", "-m", "Initial"], cancellationToken);
        return path;
    }

    private static async Task RunGitAsync(string path, string[] arguments, CancellationToken cancellationToken)
    {
        using var git = Process.Start(new ProcessStartInfo("git", ["-C", path, .. arguments]) { UseShellExecute = false, CreateNoWindow = true })!;
        await git.WaitForExitAsync(cancellationToken);
        git.ExitCode.Should().Be(0);
    }

    private static async Task<HttpClient> ConnectAsync(Process process, CancellationToken cancellationToken)
    {
        var line = await process.StandardOutput.ReadLineAsync(cancellationToken).AsTask().WaitAsync(TestTimeouts.Long, cancellationToken);
        line.Should().NotBeNull();
        using var handshake = JsonDocument.Parse(line!);
        var client = new HttpClient { BaseAddress = new Uri($"http://127.0.0.1:{handshake.RootElement.GetProperty("port").GetInt32()}") };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Token);
        return client;
    }

    private static async Task<Guid> RegisterAsync(HttpClient client, string path, CancellationToken cancellationToken)
    {
        using var repository = await PostAsync(client, "/api/repos", new { path }, cancellationToken);
        return repository.RootElement.GetProperty("id").GetGuid();
    }

    private static async Task<JsonDocument> PostAsync(HttpClient client, string route, object body, CancellationToken cancellationToken)
    {
        using var response = await client.PostAsJsonAsync(route, body, cancellationToken);
        var content = await response.Content.ReadAsStringAsync(cancellationToken);
        response.IsSuccessStatusCode.Should().BeTrue(content);
        return JsonDocument.Parse(content);
    }

    private static async Task<JsonDocument> GetAsync(HttpClient client, string route, CancellationToken cancellationToken) =>
        JsonDocument.Parse(await client.GetStringAsync(route, cancellationToken));

    private static async Task StopAsync(Process process, CancellationToken cancellationToken)
    {
        process.StandardInput.Close();
        await process.WaitForExitAsync(cancellationToken).WaitAsync(TestTimeouts.Long, cancellationToken);
    }
}
