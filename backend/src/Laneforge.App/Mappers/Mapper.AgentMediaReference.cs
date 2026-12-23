using Laneforge.Agents.Models.Events;
using Laneforge.App.Media;
using Laneforge.Contracts.Media.Models;

namespace Laneforge.App.Mappers;

internal static partial class Mapper
{
    public static AgentMediaReferenceContract Map(MediaReference reference) =>
        new(
            reference.Id,
            reference.Kind,
            Map(reference.Sources),
            reference.Name,
            reference.MediaType,
            reference.SizeBytes,
            reference.Path,
            reference.Caption,
            reference.Line);
}
