using System.Runtime.Versioning;
using System.Text;
using Laneforge.Common.Abstraction.Environment;
using Laneforge.Common.Abstraction.Processes;
using Laneforge.Common.Processes;

namespace Laneforge.Common.Executables.Unix;

[UnsupportedOSPlatform("windows")]
[SingletonService]
internal sealed class UnixLoginShellPath(IUserEnvironment environment, IProcessRunner processes)
{
    private static readonly string[] Arguments = ["-lc", "printf '\\n%s' \"$PATH\""];
    private readonly SemaphoreSlim _gate = new(1, 1);
    private string? _path;

    public async Task<string?> GetAsync(TimeSpan timeout, CancellationToken cancellationToken)
    {
        if (Volatile.Read(ref _path) is { } known)
        {
            return known;
        }

        await _gate.WaitAsync(cancellationToken);
        try
        {
            if (_path is null && await ReadAsync(timeout, cancellationToken) is { } path)
            {
                Volatile.Write(ref _path, path);
            }

            return _path;
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<string?> ReadAsync(TimeSpan timeout, CancellationToken cancellationToken)
    {
        var shell = environment.Variable("SHELL") is { Length: > 0 } configured ? configured : "/bin/sh";
        try
        {
            using var result = await processes.RunAsync(new ProcessRequest(shell, Arguments) { Timeout = timeout }, cancellationToken);
            return result.Succeeded ? LastLine(Encoding.UTF8.GetString(result.Output.WrittenSpan)) : null;
        }
        catch (Exception exception) when (exception is ProcessStartException or ProcessLineTooLongException or IOException)
        {
            return null;
        }
    }

    private static string? LastLine(string output)
    {
        var text = output.AsSpan().TrimEnd('\n');
        var line = text[(text.LastIndexOf('\n') + 1)..];
        return line.IsEmpty ? null : line.ToString();
    }
}
