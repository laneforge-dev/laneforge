namespace Laneforge.App.Workspaces.Repositories.Models;

[StoreTable("repository_task_prefixes")]
internal sealed class RepositoryTaskPrefixRecord
{
    public Guid Id { get; set; }

    [StoreForeignKey(typeof(RepositoryRecord), OnDelete = StoreDelete.Cascade)]
    [StoreIndex(With = [nameof(Position)], IsUnique = true)]
    public Guid RepositoryId { get; set; }

    [StoreIndex(IsUnique = true)]
    public string Prefix { get; set; } = "";

    public int Position { get; set; }

    [StoreIndex(With = [nameof(RepositoryId)], IsUnique = true, Filter = "{IsDefault} = 1")]
    public bool IsDefault { get; set; }

    public int NextNumber { get; set; } = 1;
}
