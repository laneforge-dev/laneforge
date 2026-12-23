using Laneforge.App.Tasks.Models;
using Laneforge.Contracts.Tasks.Models;

namespace Laneforge.App.Mappers;

internal static partial class Mapper
{
    public static TaskLabelContract Map(TaskLabelRecord label) => new(label.Id, label.Name, label.Color);
}
