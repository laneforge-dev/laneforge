using Laneforge.CommandLine.Abstraction.Repository;
using Laneforge.CommandLine.Output;
using Laneforge.Testing.Fakes;
using Laneforge.Testing.Files;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Testing.Hosting;

public sealed class ToolHarness : IDisposable
{
    private static readonly SemaphoreSlim Gate = new(1, 1);

    private readonly Func<string[], TerminalStreams, Action<IServiceCollection>?, Task<int>> _run;
    private readonly Action<IServiceCollection>? _configure;

    public ToolHarness(Func<string[], TerminalStreams, Action<IServiceCollection>?, Task<int>> run, Action<IServiceCollection>? configure = null)
    {
        _run = run;
        _configure = configure;
        Root = Path.Combine(Path.GetTempPath(), "laneforge-tests", "tools", Guid.NewGuid().ToString("N"));
        WriteFile("<Solution />", "backend", "Laneforge.slnx");
    }

    public string Root { get; }

    public string PathOf(params string[] parts) => Path.Combine([Root, .. parts]);

    public string WriteFile(string content, params string[] parts)
    {
        var path = PathOf(parts);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
        return path;
    }

    public async Task<CliResult> RunAsync(params string[] arguments)
    {
        await Gate.WaitAsync();
        try
        {
            System.Environment.ExitCode = 0;
            await using var output = new StringWriter { NewLine = "\n" };
            await using var error = new StringWriter { NewLine = "\n" };
            var streams = new TerminalStreams(output, error, Stream.Null, Stream.Null, Stream.Null);
            var exitCode = await _run(arguments, streams, Configure);
            return new CliResult(exitCode, output.ToString(), error.ToString());
        }
        finally
        {
            System.Environment.ExitCode = 0;
            Gate.Release();
        }
    }

    public void Dispose() => TestDirectory.Delete(Root);

    private void Configure(IServiceCollection services)
    {
        services.AddSingleton<IRepositoryRootLocator>(new FixedRepositoryRootLocator(Root));
        _configure?.Invoke(services);
    }
}
