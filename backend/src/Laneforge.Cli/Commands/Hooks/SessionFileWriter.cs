using Laneforge.Common.Abstraction.Environment;

namespace Laneforge.Cli.Commands.Hooks;

[SingletonService]
internal sealed class SessionFileWriter(IUserEnvironment environment, TerminalStreams streams)
{
    public const string Variable = "LANEFORGE_SESSION_FILE";

    public async Task WriteAsync(ReadOnlyMemory<byte> payload, CancellationToken cancellationToken)
    {
        if (environment.Variable(Variable) is not { Length: > 0 } path)
        {
            return;
        }

        var options = new FileStreamOptions { Mode = FileMode.Create, Access = FileAccess.Write };
        if (!OperatingSystem.IsWindows())
        {
            options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        }

        try
        {
            await using var file = new FileStream(path, options);
            await file.WriteAsync(payload, cancellationToken);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            await streams.Error.WriteLineAsync($"Laneforge could not write the session file: {exception.Message}");
        }
    }
}
