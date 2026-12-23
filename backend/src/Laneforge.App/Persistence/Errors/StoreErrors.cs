using SQLite.Framework.Enums;
using SQLite.Framework.Exceptions;

namespace Laneforge.App.Persistence.Errors;

internal static class StoreErrors
{
    public static LaneforgeException Translate(SQLiteException exception) => exception.Result switch
    {
        SQLiteResult.Constraint when exception.Message.Contains("UNIQUE constraint failed", StringComparison.Ordinal) =>
            new StoreException(LaneforgeErrorKind.Conflict, "Already exists", ErrorCodes.StoreConflict, exception.Message, exception),
        SQLiteResult.Constraint when exception.Message.Contains("FOREIGN KEY constraint failed", StringComparison.Ordinal) =>
            new StoreException(LaneforgeErrorKind.Invalid, "Unknown reference", ErrorCodes.StoreInvalidReference, exception.Message, exception),
        SQLiteResult.Busy or SQLiteResult.Locked =>
            new StoreException(LaneforgeErrorKind.Unavailable, "Database busy", ErrorCodes.StoreBusy, exception.Message, exception),
        _ => new StoreException(LaneforgeErrorKind.Failed, "Database error", ErrorCodes.StoreFailed, exception.Message, exception)
    };

    public static async Task<T> Guarded<T>(this Task<T> task)
    {
        try
        {
            return await task;
        }
        catch (SQLiteException exception)
        {
            throw Translate(exception);
        }
    }

    public static async Task Guarded(this Task task)
    {
        try
        {
            await task;
        }
        catch (SQLiteException exception)
        {
            throw Translate(exception);
        }
    }
}
