using Laneforge.App.Persistence.Connections;
using Laneforge.Testing.Fakes;
using Microsoft.Extensions.Options;

namespace Laneforge.App.IntegrationTests.Support;

internal static class Database
{
    public static LaneforgeConnectionFactory Connections(string root) =>
        new(new FakeLaneforgeDirectories(root), Options.Create(new StoreOptions()));

    public static LaneforgeConnection Open(string root) => Connections(root).Open();
}
