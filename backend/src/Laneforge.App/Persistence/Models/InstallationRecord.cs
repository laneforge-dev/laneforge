namespace Laneforge.App.Persistence.Models;

[StoreTable("installation")]
[StoreIndex(nameof(InstanceId), IsUnique = true)]
[StoreCheck("ck_installation_singleton", "singleton = 1")]
internal sealed class InstallationRecord
{
    [StoreKey]
    public int Singleton { get; set; } = 1;

    public Guid InstanceId { get; set; }
}
