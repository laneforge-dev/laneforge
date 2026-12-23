using Laneforge.App.Persistence.Connections;
using SQLite.Framework;

namespace Laneforge.App.Persistence.Models;

[SingletonService]
internal sealed class InstallationSeeder(LaneforgeConnectionFactory connections)
{
    public void EnsureRow()
    {
        using var connection = connections.Open();
        connection.Execute(
            $"INSERT INTO {InstallationTable.Name} ({InstallationColumns.Singleton}, {InstallationColumns.InstanceId}) VALUES (1, @id) ON CONFLICT ({InstallationColumns.Singleton}) DO NOTHING;",
            new SQLiteParameter { Name = "@id", Value = SqliteValues.FromGuid(Guid.NewGuid()) });
    }
}
