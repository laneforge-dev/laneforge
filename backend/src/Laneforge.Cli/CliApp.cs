using System.Reflection;

namespace Laneforge.Cli;

internal static class CliApp
{
    internal const int UsageErrorExitCode = 64;

    public static async Task<int> RunAsync(string[] args)
    {
        ConsoleApp.LogError = message => Console.Error.WriteLine(message);
        ConsoleApp.Version = typeof(CliApp).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
            .InformationalVersion;

        var app = ConsoleApp.Create();
        app.ConfigureServices(services => services.AddLaneforgeCoreServices());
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
