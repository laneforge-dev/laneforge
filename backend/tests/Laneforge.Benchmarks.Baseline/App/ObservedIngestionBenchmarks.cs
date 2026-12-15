using System.Diagnostics;
using System.Net.Http.Json;
using BenchmarkDotNet.Attributes;
using Laneforge.Benchmarks.Baseline.Server;
using Laneforge.Contracts.Common;
using Laneforge.Contracts.Features.Agents.Models;
using Laneforge.Contracts.Features.Repositories.Endpoints.RegisterRepository;
using Laneforge.Contracts.Features.SessionImports.Endpoints.ImportSessions;
using Laneforge.Contracts.Features.SessionImports.Models;
using Laneforge.Host.Common.Infrastructure.Json;

namespace Laneforge.Benchmarks.Baseline.App;

[Scenario("POST /api/session-imports -> ImportSessionsCommandHandler -> ObservedSessionIngestor.ImportAsync")]
public class ObservedIngestionBenchmarks : BenchmarkBase
{
    private OldHost _host = null!;
    private string _repository = "";
    private string _projects = "";
    private string _transcript = "";
    private string _externalSessionId = "";
    private int _import;

    [GlobalSetup]
    public void Setup()
    {
        _host = OldHost.Start();
        _repository = Path.Combine(_host.RootPath, "repo");
        _projects = Path.Combine(_host.ClaudeProjectsPath, "-repo");
        Directory.CreateDirectory(_repository);
        Directory.CreateDirectory(_projects);
        RunGit(_repository, "init", "-q", "-b", "main");
        RunGit(_repository, "-c", "user.name=Bench", "-c", "user.email=bench@laneforge.invalid", "commit", "-q", "--allow-empty", "-m", "Initial");
        _transcript = BenchmarkFixtures.Text("observed/claude-20mb.jsonl").Replace("\"cwd\":\"/repo\"", $"\"cwd\":\"{_repository}\"", StringComparison.Ordinal);
        using var registered = _host.Client.PostAsJsonAsync(
                ApiRoutes.Repositories.Collection,
                new RegisterRepositoryRequest(_repository),
                LaneforgeJsonContext.Default.RegisterRepositoryRequest)
            .GetAwaiter()
            .GetResult();
        registered.EnsureSuccessStatusCode();
    }

    [GlobalCleanup]
    public void Cleanup() => _host.Dispose();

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
        using var response = await _host.Client.PostAsJsonAsync(
            ApiRoutes.SessionImports.Collection,
            new ImportSessionsRequest([new SessionImportKeyContract(AgentVendorContract.ClaudeCode, _externalSessionId)]),
            LaneforgeJsonContext.Default.ImportSessionsRequest);
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.ImportSessionsResponse);
        if (result is not { Imported.Count: 1 })
        {
            throw new InvalidOperationException($"Import of {_externalSessionId} was skipped: {string.Join(",", result?.Skipped.Select(skip => skip.Reason.ToString()) ?? [])}");
        }

        return result.Imported.Count;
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
