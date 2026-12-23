namespace Laneforge.Migrations.Ef;

internal sealed class DotnetEfFailedException(string detail)
    : MigrationsException(
        LaneforgeErrorKind.Failed,
        "dotnet ef failed",
        MigrationsErrorCodes.DotnetEfFailed,
        detail)
{
    public string Detail { get; } = detail;

    public override IReadOnlyDictionary<string, string> Values => new ErrorValues { { ErrorValues.Detail, Detail } };
}
