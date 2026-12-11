namespace Laneforge.Host.Features.LaneGit.Endpoints.OpenLaneInEditor;

internal sealed record OpenLaneInEditorCommand(Guid RepositoryId, string LaneId, string? Path) : ICommand;
