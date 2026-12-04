namespace Laneforge.Core.Store.Models;

internal sealed record Installation
{
    public Installation()
    {
    }

    public Installation(Guid instanceId)
    {
        InstanceId = instanceId;
    }

    public Guid InstanceId { get; set; }
}
