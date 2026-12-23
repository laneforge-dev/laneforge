namespace Laneforge.App.Persistence.Models;

[StoreTable("installation")]
[StoreCheck("ck_installation_singleton", "{Singleton} = 1")]
internal sealed class InstallationRecord
{
    [StoreKey]
    public int Singleton { get; set; } = 1;

    [StoreIndex(IsUnique = true)]
    public Guid InstanceId { get; set; }
}
