using Laneforge.App.Media.Models;
using Laneforge.Contracts.Media.Models;

namespace Laneforge.App.Media;

internal readonly record struct SessionMediaSnapshot(
    AgentMediaKindContract Kind,
    int Sources,
    string Name,
    string MediaType,
    long? SizeBytes,
    string? BlobId,
    string? Path,
    string? Caption,
    long EventSequence)
{
    public static SessionMediaSnapshot Of(SessionMediaRecord row) =>
        new(row.Kind, row.Sources, row.Name, row.MediaType, row.SizeBytes, row.BlobId, row.Path, row.Caption, row.EventSequence);
}
