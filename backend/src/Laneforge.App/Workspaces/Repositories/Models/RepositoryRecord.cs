namespace Laneforge.App.Workspaces.Repositories.Models;

[StoreTable("repositories")]
[StoreIndex(nameof(Path), IsUnique = true, Filter = "deleted_at IS NULL")]
internal sealed class RepositoryRecord
{
    [StoreKey]
    public Guid Id { get; set; }

    public string Path { get; set; } = "";

    public string Name { get; set; } = "";

    public string BaseBranch { get; set; } = "";

    public DateTimeOffset RegisteredAt { get; set => field = value.ToUniversalTime(); }

    public DateTimeOffset? DeletedAt { get; set => field = value?.ToUniversalTime(); }
}
