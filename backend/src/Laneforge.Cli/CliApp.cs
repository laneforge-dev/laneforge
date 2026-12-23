using System.Globalization;
using System.Reflection;
using Laneforge.Cli.Commands.Hooks;
using Laneforge.Cli.Commands.Launch;
using Laneforge.CommandLine;
using Laneforge.Common.Processes;

namespace Laneforge.Cli;

internal static class CliApp
{
    public static Task<int> RunAsync(string[] args, TerminalStreams streams, Action<IServiceCollection>? configureServices = null)
    {
        if (args is [ProcessInterruptHelper.Command, var processId])
        {
            return Task.FromResult(int.TryParse(processId, CultureInfo.InvariantCulture, out var id) ? ProcessInterruptHelper.Run(id) : CommandExitCodes.Failed);
        }

        if (HookStart.Matches(args))
        {
            return HookStart.RunAsync(args, streams, configureServices);
        }

        return args is [LaunchCommand.Name, var agentId, .. var arguments] && !IsHelp(agentId)
            ? LaunchAsync(agentId, arguments, streams, configureServices)
            : RunCommandAsync(args, streams, configureServices);
    }

    private static async Task<int> LaunchAsync(string agentId, string[] arguments, TerminalStreams streams, Action<IServiceCollection>? configureServices)
    {
        var services = new ServiceCollection().AddHookServices(streams);
        configureServices?.Invoke(services);
        await using var provider = services.BuildServiceProvider();
        try
        {
            return await provider.GetRequiredService<LaunchCommand>().RunAsync(agentId, arguments, CancellationToken.None);
        }
        catch (LaneforgeException exception)
        {
            await streams.Error.WriteLineAsync(exception.Message);
            return CommandExitCodes.Of(exception.Kind);
        }
    }

    private static async Task<int> RunCommandAsync(string[] args, TerminalStreams streams, Action<IServiceCollection>? configureServices)
    {
        ConsoleApp.Log = streams.Output.WriteLine;
        ConsoleApp.LogError = streams.Error.WriteLine;
        ConsoleApp.Version = typeof(CliApp).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
            .InformationalVersion;

        var app = ConsoleApp.Create();
        app.ConfigureGlobalOptions((ref builder) =>
            new CliGlobalOptions(builder.AddGlobalOption<bool>("--json", "Print JSON")));
        app.ConfigureServices((context, _, services) =>
        {
            services.AddSingleton((CliGlobalOptions)context.GlobalOptions!).AddCommandServices(streams);
            configureServices?.Invoke(services);
        });
        app.UseFilter<CliErrorFilter>();
        return await CommandLineApp.RunAsync(args, streams, arguments => app.RunAsync(arguments));
    }

    private static bool IsHelp(string argument) => argument is "--help" or "-h";
}
