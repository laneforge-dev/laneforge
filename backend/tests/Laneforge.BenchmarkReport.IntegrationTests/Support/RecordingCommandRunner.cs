using Laneforge.BenchmarkReport.Abstraction.Running;

namespace Laneforge.BenchmarkReport.IntegrationTests.Support;

internal sealed class RecordingCommandRunner : ICommandRunner
{
    public List<string> Calls { get; } = [];

    public Dictionary<string, IReadOnlyDictionary<string, string>> Environments { get; } = new(StringComparer.Ordinal);

    public double IdlePercent { get; set; } = 95;

    public Action<IReadOnlyList<string>>? OnBenchmark { get; set; }

    public Task<string> CaptureAsync(string fileName, IReadOnlyList<string> arguments, string workingDirectory, CancellationToken cancellationToken)
    {
        Calls.Add(Describe(fileName, arguments));
        if (fileName == "git" && arguments is ["worktree", "add", "--detach", var path, _])
        {
            Directory.CreateDirectory(path);
        }
        else if (fileName == "git" && arguments is ["worktree", "remove", "--force", var removed])
        {
            Directory.Delete(removed, true);
        }

        var output = fileName switch
        {
            "top" => FormattableString.Invariant($"CPU usage: 1.0% user, 1.0% sys, 98.0% idle\nCPU usage: 2.0% user, 1.0% sys, {IdlePercent:0.0}% idle\n"),
            "powershell" => FormattableString.Invariant($"{100 - IdlePercent}"),
            _ => string.Empty
        };
        return Task.FromResult(output);
    }

    public Task RunAsync(
        string fileName,
        IReadOnlyList<string> arguments,
        string workingDirectory,
        IReadOnlyDictionary<string, string> environment,
        CancellationToken cancellationToken)
    {
        var call = Describe(fileName, arguments);
        Calls.Add(call);
        Environments[call] = environment;
        OnBenchmark?.Invoke(arguments);
        return Task.CompletedTask;
    }

    private static string Describe(string fileName, IReadOnlyList<string> arguments) => $"{fileName} {string.Join(' ', arguments)}";
}
