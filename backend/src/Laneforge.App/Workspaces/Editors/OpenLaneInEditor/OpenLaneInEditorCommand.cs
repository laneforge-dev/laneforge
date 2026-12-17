using Mediator;

namespace Laneforge.App.Workspaces.Editors.OpenLaneInEditor;

public sealed record OpenLaneInEditorCommand(Guid RepositoryId, Guid LaneId, string? Path) : ICommand;
