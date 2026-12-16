namespace Laneforge.App.Persistence.Migrations;

internal sealed class StoreSchemaException(string title, string errorCode, string message, string migration)
    : LaneforgeException(LaneforgeErrorKind.Unavailable, title, errorCode, message, null)
{
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "migration", migration } };

    public static StoreSchemaException Unknown(string file) =>
        new("Database is newer than this app", ErrorCodes.StoreSchemaUnknown, $"The database contains migration '{file}', which this Laneforge version does not know.", file);

    public static StoreSchemaException Pending(string file) =>
        new("Database is not up to date", ErrorCodes.StoreSchemaPending, $"Migration '{file}' has not run yet. Start the Laneforge app, then try again.", file);
}
