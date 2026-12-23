using System.Runtime.InteropServices;

namespace Laneforge.Common.Processes.Ownership;

public static class ProcessGuard
{
    public const string Command = "__guard";

    private static readonly TimeSpan Grace = TimeSpan.FromSeconds(2);

    public static async Task<int> RunAsync(string ledgerFile)
    {
        using var interrupt = Ignore(PosixSignal.SIGINT);
        using var terminate = Ignore(PosixSignal.SIGTERM);
        using var hangUp = Ignore(PosixSignal.SIGHUP);
        using var quit = Ignore(PosixSignal.SIGQUIT);
        await using (var input = Console.OpenStandardInput())
        {
            await input.CopyToAsync(Stream.Null);
        }

        await new ProcessLedger(ledgerFile).EndAsync(Grace);
        return 0;
    }

    private static PosixSignalRegistration Ignore(PosixSignal signal) =>
        PosixSignalRegistration.Create(signal, static context => context.Cancel = true);
}
