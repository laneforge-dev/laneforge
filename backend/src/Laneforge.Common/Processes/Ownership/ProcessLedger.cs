using System.Diagnostics;

namespace Laneforge.Common.Processes.Ownership;

internal sealed class ProcessLedger(string filePath)
{
    private const string Extension = ".ledger";
    private static readonly TimeSpan ExitWait = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(50);

    public string FilePath => filePath;

    public static ProcessLedger For(string folder, ProcessIdentity host) => new(Path.Combine(folder, host + Extension));

    public static IReadOnlyList<ProcessLedger> Abandoned(string folder) =>
    [
        .. Directory.EnumerateFiles(folder, "*" + Extension)
            .Where(static file => ProcessIdentity.Parse(Path.GetFileNameWithoutExtension(file)) is { IsRunning: false })
            .Select(static file => new ProcessLedger(file))
    ];

    public void Add(ProcessIdentity process)
    {
        using var stream = new FileStream(filePath, FileMode.Append, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete);
        using var writer = new StreamWriter(stream);
        writer.WriteLine(process.ToString());
    }

    public async Task EndAsync(TimeSpan grace)
    {
        var running = Running();
        await WaitForExitAsync(running, grace);
        foreach (var process in running)
        {
            process.EndTree();
        }

        await WaitForExitAsync(running, ExitWait);
        if (running.Count == 0)
        {
            Delete();
        }
    }

    private static async Task WaitForExitAsync(List<ProcessIdentity> processes, TimeSpan limit)
    {
        var started = Stopwatch.GetTimestamp();
        while (true)
        {
            processes.RemoveAll(static process => !process.IsRunning);
            if (processes.Count == 0 || Stopwatch.GetElapsedTime(started) >= limit)
            {
                return;
            }

            await Task.Delay(PollInterval, TimeProvider.System);
        }
    }

    private List<ProcessIdentity> Running()
    {
        try
        {
            return [.. File.ReadLines(filePath).Select(ProcessIdentity.Parse).OfType<ProcessIdentity>().Where(static process => process.IsRunning)];
        }
        catch (IOException)
        {
            return [];
        }
    }

    private void Delete()
    {
        try
        {
            File.Delete(filePath);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
        }
    }
}
