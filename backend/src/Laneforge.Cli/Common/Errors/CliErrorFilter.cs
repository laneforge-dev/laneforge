using Laneforge.Core.Abstraction.Common;

namespace Laneforge.Cli.Common.Errors;

internal sealed class CliErrorFilter(ConsoleAppFilter next, TerminalWriter writer) : ConsoleAppFilter(next)
{
    public override async Task InvokeAsync(ConsoleAppContext context, CancellationToken cancellationToken)
    {
        try
        {
            await Next.InvokeAsync(context, cancellationToken);
        }
        catch (Exception exception) when (exception is ILaneforgeException)
        {
            Environment.ExitCode = await writer.FailAsync(exception.Message, cancellationToken);
        }
    }
}
