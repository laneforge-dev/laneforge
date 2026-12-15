using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Workspaces.Lanes.Exceptions;
using Laneforge.App.Workspaces.Lanes.Persistence;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Common.Abstraction.Paths;
using Mediator;

namespace Laneforge.App.Workspaces.Editors.OpenLaneInEditor;

internal sealed class OpenLaneInEditorHandler(ILaneforgeStore store, EditorLauncher launcher, IPathRules paths) : ICommandHandler<OpenLaneInEditorCommand>
{
    public async ValueTask<Unit> Handle(OpenLaneInEditorCommand command, CancellationToken cancellationToken)
    {
        var lane = await store.Lanes.GetActiveAsync(command.RepositoryId, command.LaneId, cancellationToken);
        if (lane.Kind != LaneKind.Branch || lane.WorktreePath is not { } worktreePath || !Directory.Exists(worktreePath))
        {
            throw new LaneGitUnavailableException(lane.Id);
        }

        string? file = null;
        if (command.Path is { } relative)
        {
            file = Path.GetFullPath(Path.Combine(worktreePath, relative));
            if (!paths.IsSameOrUnder(file, worktreePath))
            {
                throw new LaneFileNotFoundException(lane.Id, relative);
            }
        }

        await launcher.OpenAsync(worktreePath, file, cancellationToken);
        return Unit.Value;
    }
}
