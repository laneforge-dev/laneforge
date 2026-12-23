using System.Text;
using Laneforge.Cli;
using Laneforge.CommandLine.Output;
using Laneforge.Common.Abstraction.Environment;
using Laneforge.Testing.Environment;
using Laneforge.Testing.Files;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Testing.Hosting;

public sealed class CliHarness : IDisposable
{
    private static readonly SemaphoreSlim Gate = new(1, 1);

    private readonly Action<IServiceCollection>? _configure;

    public CliHarness(Action<IServiceCollection>? configure = null)
    {
        _configure = configure;
        Root = Path.Combine(Path.GetTempPath(), "laneforge-tests", "cli", Guid.NewGuid().ToString("N"));
        DataRoot = Path.Combine(Root, "data");
        Directory.CreateDirectory(DataRoot);
        Environment = new TestUserEnvironment(Root).With("LANEFORGE_DATA_DIR", DataRoot);
    }

    public string Root { get; }

    public string DataRoot { get; }

    public TestUserEnvironment Environment { get; }

    public Task<CliResult> RunAsync(params string[] arguments) => RunWithInputAsync(string.Empty, arguments);

    public async Task<CliResult> RunWithInputAsync(string input, params string[] arguments)
    {
        await Gate.WaitAsync();
        try
        {
            System.Environment.ExitCode = 0;
            using var output = new MemoryStream();
            using var error = new MemoryStream();
            using var standardInput = new MemoryStream(Encoding.UTF8.GetBytes(input));
            await using var outputWriter = new StreamWriter(output, new UTF8Encoding(false)) { AutoFlush = true };
            await using var errorWriter = new StreamWriter(error, new UTF8Encoding(false)) { AutoFlush = true };
            var streams = new TerminalStreams(outputWriter, errorWriter, standardInput, output, error);
            var exitCode = await CliApp.RunAsync(arguments, streams, Configure);
            return new CliResult(exitCode, Encoding.UTF8.GetString(output.ToArray()), Encoding.UTF8.GetString(error.ToArray()));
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
        services.AddSingleton<IUserEnvironment>(Environment);
        _configure?.Invoke(services);
    }
}
