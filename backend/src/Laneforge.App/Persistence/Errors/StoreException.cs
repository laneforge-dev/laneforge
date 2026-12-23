namespace Laneforge.App.Persistence.Errors;

internal sealed class StoreException(LaneforgeErrorKind kind, string title, string errorCode, string message, Exception inner)
    : LaneforgeException(kind, title, errorCode, message, inner)
{
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { ErrorValues.Detail, message } };
}
