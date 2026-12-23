namespace Laneforge.App.Workspaces.Repositories.Models;

[StoreTable("retired_task_prefixes")]
internal sealed class RetiredTaskPrefixRecord
{
    [StoreKey]
    public string Prefix { get; set; } = "";

    public int NextNumber { get; set; }
}
