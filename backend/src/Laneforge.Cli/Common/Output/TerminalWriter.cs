namespace Laneforge.Cli.Common.Output;

[SingletonService]
internal sealed class TerminalWriter(CliGlobalOptions options, TerminalStreams streams, IServiceProvider services)
{
    public const int FailureExitCode = 1;

    public async Task WriteAsync<T>(T output, CancellationToken cancellationToken)
    {
        if (options.Json)
        {
            await streams.Output.WriteLineAsync(CliJson.Serialize(output).AsMemory(), cancellationToken);
            return;
        }

        services.GetRequiredService<IOutputPrinter<T>>().Print(output, streams.Output);
    }

    public async Task<int> FailAsync(string message, CancellationToken cancellationToken)
    {
        await streams.Error.WriteLineAsync(message.AsMemory(), cancellationToken);
        return FailureExitCode;
    }
}
