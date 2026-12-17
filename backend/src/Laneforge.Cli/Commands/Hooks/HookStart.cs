namespace Laneforge.Cli.Commands.Hooks;

internal static class HookStart
{
    public static bool Matches(string[] args) =>
        args is [HookCommand.Name, var agentId, var hookKind] && !agentId.StartsWith('-') && !hookKind.StartsWith('-');

    public static async Task<int> RunAsync(string[] args, TerminalStreams streams, Action<IServiceCollection>? configureServices)
    {
        var services = new ServiceCollection().AddHookServices(streams);
        configureServices?.Invoke(services);
        await using var provider = services.BuildServiceProvider();
        return await provider.GetRequiredService<HookCommand>().RunAsync(args[1], args[2], CancellationToken.None);
    }
}
