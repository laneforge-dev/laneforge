namespace Laneforge.Migrations.Errors;

internal sealed class MigrationsErrorFilter(ConsoleAppFilter next, TerminalStreams streams) : ConsoleAppFilter(next)
{
    public override async Task InvokeAsync(ConsoleAppContext context, CancellationToken cancellationToken)
    {
        try
        {
            await Next.InvokeAsync(context, cancellationToken);
        }
        catch (LaneforgeException exception)
        {
            await streams.Error.WriteLineAsync(exception.Message.AsMemory(), cancellationToken);
            Environment.ExitCode = CommandExitCodes.Of(exception.Kind);
        }
        catch (ArgumentParseFailedException exception)
        {
            await streams.Error.WriteLineAsync(exception.Message.AsMemory(), cancellationToken);
            Environment.ExitCode = CommandExitCodes.Usage;
        }
    }
}
