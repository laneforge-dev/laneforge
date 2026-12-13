using Laneforge.Generators;

namespace Laneforge.Core.Store.Models;

[StoreTable("installation")]
[StoreIndex(nameof(InstanceId), IsUnique = true)]
internal sealed record Installation
{
    public Installation()
    {
    }

    public Installation(Guid instanceId)
    {
        InstanceId = instanceId;
    }

    [StoreKey]
    public int Singleton { get; set; } = 1;

    public Guid InstanceId { get; set; }
}
