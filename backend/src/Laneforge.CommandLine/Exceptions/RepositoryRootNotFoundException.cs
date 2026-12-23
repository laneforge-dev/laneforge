using Laneforge.CommandLine.Errors;

namespace Laneforge.CommandLine.Exceptions;

public sealed class RepositoryRootNotFoundException(string start)
    : LaneforgeException(
        LaneforgeErrorKind.NotFound,
        "Laneforge repository not found",
        CommandLineErrorCodes.RepositoryNotFound,
        $"no Laneforge repository above {start}")
{
    public string Start { get; } = start;

    public override IReadOnlyDictionary<string, string> Values => new ErrorValues { { "start", Start } };
}
