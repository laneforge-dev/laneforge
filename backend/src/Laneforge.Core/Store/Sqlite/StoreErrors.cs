using Laneforge.Core.Store.Exceptions;
using SQLite.Framework.Enums;
using SQLite.Framework.Exceptions;

namespace Laneforge.Core.Store.Sqlite;

internal static class StoreErrors
{
    private const string UniqueConstraintMessage = "UNIQUE constraint failed";

    public static Exception Translate(SQLiteException exception) =>
        exception.Result == SQLiteResult.Constraint &&
        exception.Message.StartsWith(UniqueConstraintMessage, StringComparison.Ordinal)
            ? new StoreConflictException(exception.Message, exception)
            : new StoreException(exception.Message, exception);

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
