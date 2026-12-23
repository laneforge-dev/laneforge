namespace Laneforge.App.Workspaces.Repositories.Models;

[StoreTable("repositories")]
internal sealed class RepositoryRecord
{
    public Guid Id { get; set; }

    [StoreIndex(IsUnique = true, Filter = "{DeletedAt} IS NULL")]
    public string Path { get; set; } = "";

    public string Name { get; set; } = "";

    public string BaseBranch { get; set; } = "";

    public DateTimeOffset RegisteredAt { get; set; }

    public DateTimeOffset? DeletedAt { get; set; }
}
