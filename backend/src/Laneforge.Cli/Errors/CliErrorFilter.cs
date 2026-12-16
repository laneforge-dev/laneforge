namespace Laneforge.Cli.Errors;

internal sealed class CliErrorFilter(ConsoleAppFilter next, TerminalWriter writer) : ConsoleAppFilter(next)
{
    public override async Task InvokeAsync(ConsoleAppContext context, CancellationToken cancellationToken)
    {
        try
        {
            await Next.InvokeAsync(context, cancellationToken);
        }
        catch (LaneforgeException exception)
        {
            await writer.ErrorAsync(exception.Message, cancellationToken);
            Environment.ExitCode = CliExitCodes.Of(exception.Kind);
        }
        catch (ArgumentParseFailedException exception)
        {
            await writer.ErrorAsync(exception.Message, cancellationToken);
            Environment.ExitCode = CliExitCodes.Usage;
        }
    }
}
