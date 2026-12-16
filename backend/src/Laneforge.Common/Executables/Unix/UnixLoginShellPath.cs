using System.Diagnostics;
using System.Runtime.Versioning;
using Laneforge.Common.Abstraction.Environment;

namespace Laneforge.Common.Executables.Unix;

[UnsupportedOSPlatform("windows")]
[SingletonService]
internal sealed class UnixLoginShellPath(IUserEnvironment environment, TimeProvider time)
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private string? _path;
    private bool _loaded;

    public async Task<string?> GetAsync(TimeSpan timeout, CancellationToken cancellationToken)
    {
        if (_loaded)
        {
            return _path;
        }

        await _gate.WaitAsync(cancellationToken);
        try
        {
            if (_loaded)
            {
                return _path;
            }

            _path = await ReadAsync(timeout, cancellationToken);
            _loaded = true;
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
        var startInfo = new ProcessStartInfo(shell)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };
        startInfo.ArgumentList.Add("-lc");
        startInfo.ArgumentList.Add("printf %s \"$PATH\"");
        try
        {
            using var process = Process.Start(startInfo);
            if (process is null)
            {
                return null;
            }

            using var timeoutSource = new CancellationTokenSource(timeout, time);
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutSource.Token);
            var output = process.StandardOutput.ReadToEndAsync(linked.Token);
            await process.WaitForExitAsync(linked.Token);
            return process.ExitCode == 0 ? await output : null;
        }
        catch (Exception exception) when (exception is IOException or System.ComponentModel.Win32Exception or InvalidOperationException or OperationCanceledException)
        {
            return null;
        }
    }
}
