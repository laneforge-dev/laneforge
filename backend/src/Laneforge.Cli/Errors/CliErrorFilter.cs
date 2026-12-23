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
            await writer.ErrorAsync(MessageCatalog.Translate(exception.ErrorCode, exception.Message, exception.Values), cancellationToken);
            Environment.ExitCode = CommandExitCodes.Of(exception.Kind);
        }
        catch (ArgumentParseFailedException exception)
        {
            await writer.ErrorAsync(exception.Message, cancellationToken);
            Environment.ExitCode = CommandExitCodes.Usage;
        }
    }
}
