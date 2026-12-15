using System.Diagnostics;
using System.Net.Http.Json;
using BenchmarkDotNet.Attributes;
using Laneforge.Agents.Claude;
using Laneforge.App.Settings.Models;
using Laneforge.Benchmarks.Server;
using Laneforge.Common.Abstraction.Settings;
using Laneforge.Contracts.Common;
using Laneforge.Contracts.Json;
using Laneforge.Contracts.Sessions.Models;
using Laneforge.Contracts.Sessions.Requests;
using Laneforge.Contracts.Workspaces.Requests;
using Laneforge.Testing.Fakes;
using Laneforge.Testing.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Laneforge.Benchmarks.App;

[Scenario(
    "Observed ingestion",
    "POST /api/session-imports -> ImportSessionsHandler -> ObservedIngestion.ImportAsync",
    86,
    "69/86-s-sessions-live",
    "first import of one terminal session from `observed/claude-20mb.jsonl` (cwd rewritten to a registered git repository, session id made unique per iteration), sent as in-process HTTP to the running server")]
public class ObservedIngestionBenchmarks : BenchmarkBase
{
    private ServerBenchmarkWorld _world = null!;
    private string _root = "";
    private string _repository = "";
    private string _projects = "";
    private string _transcript = "";
    private string _externalSessionId = "";
    private int _import;

    [GlobalSetup]
    public void Setup()
    {
        _root = Path.Combine(Path.GetTempPath(), "laneforge-ingestion-" + Guid.NewGuid().ToString("N"));
        _repository = Path.Combine(_root, "repo");
        _projects = Path.Combine(_root, "claude", "projects", "-repo");
        Directory.CreateDirectory(_repository);
        Directory.CreateDirectory(_projects);
        RunGit(_repository, "init", "-q", "-b", "main");
        RunGit(_repository, "-c", "user.name=Bench", "-c", "user.email=bench@laneforge.invalid", "commit", "-q", "--allow-empty", "-m", "Initial");
        _transcript = BenchmarkFixtures.Text("observed/claude-20mb.jsonl").Replace("\"cwd\":\"/repo\"", $"\"cwd\":\"{_repository}\"", StringComparison.Ordinal);
        var settings = new AgentsSettings
        {
            Agents = new Dictionary<string, AgentEntrySettings>(StringComparer.Ordinal)
            {
                [ClaudeAgent.Id.Value] = new() { HomePath = Path.Combine(_root, "claude") }
            }
        };
        var builder = AppHarness.Create()
            .WithRealGit()
            .WithConfiguration("Logging:LogLevel:Default", "Warning")
            .WithServices(services =>
            {
                services.RemoveAll<ISettings<AgentsSettings>>();
                services.AddSingleton<ISettings<AgentsSettings>>(new InMemorySettings<AgentsSettings>(settings));
            });
        _world = ServerBenchmarkWorld.Start(builder);
        using var registered = _world.Ui.PostAsJsonAsync(
                ApiRoutes.Repositories.Collection,
                new RegisterRepositoryRequest(_repository),
                ContractsJsonContext.Default.RegisterRepositoryRequest)
            .GetAwaiter()
            .GetResult();
        registered.EnsureSuccessStatusCode();
    }

    [GlobalCleanup]
    public void Cleanup()
    {
        _world.Dispose();
        Directory.Delete(_root, true);
    }

    [IterationSetup]
    public void WriteTranscript()
    {
        _externalSessionId = $"bench-{++_import:0000}-{Guid.NewGuid():N}";
        File.WriteAllText(
            Path.Combine(_projects, _externalSessionId + ".jsonl"),
            _transcript.Replace("\"sessionId\":\"s\"", $"\"sessionId\":\"{_externalSessionId}\"", StringComparison.Ordinal));
    }

    [Benchmark]
    [InvocationCount(1)]
    public async Task<int> FirstImport()
    {
        using var response = await _world.Ui.PostAsJsonAsync(
            ApiRoutes.SessionImports.Collection,
            new ImportSessionsRequest([new SessionImportKeyContract(ClaudeAgent.Id.Value, _externalSessionId)]));
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadAsStringAsync();
        if (!body.Contains("\"skipped\":[]", StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"Import of {_externalSessionId} was skipped: {body}");
        }

        return body.Length;
    }

    private static void RunGit(string directory, params string[] arguments)
    {
        var info = new ProcessStartInfo("git") { WorkingDirectory = directory, UseShellExecute = false };
        foreach (var argument in arguments)
        {
            info.ArgumentList.Add(argument);
        }

        using var process = Process.Start(info)!;
        process.WaitForExit();
    }
}
