namespace Laneforge.Cli.Output;

[SingletonService]
internal sealed class TerminalWriter(CliGlobalOptions options, TerminalStreams streams, IServiceProvider services)
{
    public async Task WriteAsync<T>(T output, CancellationToken cancellationToken)
    {
        if (options.Json)
        {
            await streams.Output.WriteLineAsync(CliJson.Serialize(output).AsMemory(), cancellationToken);
            return;
        }

        services.GetRequiredService<IOutputPrinter<T>>().Print(output, streams.Output);
    }

    public Task ErrorAsync(string message, CancellationToken cancellationToken) =>
        streams.Error.WriteLineAsync(message.AsMemory(), cancellationToken);
}
