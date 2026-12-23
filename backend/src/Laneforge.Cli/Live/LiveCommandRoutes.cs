using Laneforge.App.Abstraction.Live;

namespace Laneforge.Cli.Live;

internal static class LiveCommandRoutes
{
    public static Task<TResult> SendAsync<TResult>(ILiveCommand<TResult> command) =>
        throw new NotSupportedException($"The Laneforge CLI has no route for '{command.GetType().Name}'.");
}
