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
            "INSERT INTO installation (singleton, instance_id) VALUES (1, @id) ON CONFLICT (singleton) DO NOTHING;",
            new SQLiteParameter { Name = "@id", Value = SqliteValues.FromGuid(Guid.NewGuid()) });
    }
}
