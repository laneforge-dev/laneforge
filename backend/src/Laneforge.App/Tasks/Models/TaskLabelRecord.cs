using Laneforge.App.Workspaces.Repositories.Models;

namespace Laneforge.App.Tasks.Models;

[StoreTable("labels")]
internal sealed class TaskLabelRecord
{
    public Guid Id { get; set; }

    [StoreForeignKey(typeof(RepositoryRecord), OnDelete = StoreDelete.Cascade)]
    [StoreIndex(With = [nameof(Name)], IsUnique = true)]
    public Guid RepositoryId { get; set; }

    public string Name { get; set; } = "";

    public string Color { get; set; } = "";
}
