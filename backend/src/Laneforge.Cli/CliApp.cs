using System.Reflection;
using Laneforge.Cli.Commands.Launch;
using Laneforge.Cli.Features.Claude;
using Laneforge.Core.Common.Composition;
using Microsoft.Extensions.Configuration;

namespace Laneforge.Cli;

internal static class CliApp
{
    internal const int UsageErrorExitCode = 64;

    public static async Task<int> RunAsync(string[] args)
    {
        if (args is ["claude", .. var claudeArguments])
        {
            await using var services = new ServiceCollection()
                .AddSingleton<IConfiguration>(new ConfigurationBuilder().Build())
                .AddLaneforgeCoreServices()
                .AddCoreOptions()
                .AddCli()
                .BuildServiceProvider();
            return await services.GetRequiredService<ClaudeLauncher>().RunAsync(claudeArguments);
        }

        if (args is [LaunchCommand.Name, var agentId, .. var launchArguments])
        {
            await using var services = new ServiceCollection()
                .AddSingleton<IConfiguration>(new ConfigurationBuilder().Build())
                .AddLaneforgeCoreServices()
                .AddCoreOptions()
                .AddCli()
                .BuildServiceProvider();
            return await services.GetRequiredService<LaunchCommand>().RunAsync(agentId, launchArguments, CancellationToken.None);
        }

        if (OperatingSystem.IsWindows() && args is [WindowsConsole.InterruptCommand, var pid])
        {
            return int.TryParse(pid, out var id) && WindowsConsole.SendInterrupt(id) ? 0 : 1;
        }

        ConsoleApp.LogError = message => Console.Error.WriteLine(message);
        ConsoleApp.Version = typeof(CliApp).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
            .InformationalVersion;

        var app = ConsoleApp.Create();
        app.ConfigureGlobalOptions((ref builder) =>
            new CliGlobalOptions(builder.AddGlobalOption<bool>("--json", "Print JSON")));
        app.ConfigureServices((context, _, services) => services
            .AddSingleton((CliGlobalOptions)context.GlobalOptions!)
            .AddSingleton<IConfiguration>(new ConfigurationBuilder().Build())
            .AddSingleton(TerminalStreams.Console)
            .AddLaneforgeCoreServices()
            .AddCoreOptions()
            .AddCli());
        app.UseFilter<CliErrorFilter>();
        await app.RunAsync(args);
        if (Environment.ExitCode != UsageErrorExitCode)
        {
            return Environment.ExitCode;
        }

        await Console.Error.WriteLineAsync(args.Length == 0
            ? "Required command was not provided."
            : $"Unrecognized command or argument '{args[0]}'.");
        await app.RunAsync(["--help"]);
        return 1;
    }
}
