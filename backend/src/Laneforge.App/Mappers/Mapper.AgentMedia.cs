using Laneforge.Agents.Models.Events;
using Laneforge.App.Media;
using Laneforge.App.Media.Models;
using Laneforge.Contracts.Media.Models;

namespace Laneforge.App.Mappers;

internal static partial class Mapper
{
    public static AgentMediaContract Map(SessionMediaRecord record) =>
        new(
            record.Id,
            record.SessionId,
            record.Kind,
            Map((AgentMediaSources)record.Sources),
            record.Name,
            record.MediaType,
            record.SizeBytes,
            record.Path,
            record.Caption,
            record.EventSequence,
            record.CreatedAt,
            MediaFiles.IsMissing(record));
}
