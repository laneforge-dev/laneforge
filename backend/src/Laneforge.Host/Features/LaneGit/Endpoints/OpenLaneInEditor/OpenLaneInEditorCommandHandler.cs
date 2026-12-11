using Laneforge.Host.Features.LaneGit.Exceptions;
using Laneforge.Host.Features.LaneGit.Services;
using Laneforge.Host.Features.Settings.Services;

namespace Laneforge.Host.Features.LaneGit.Endpoints.OpenLaneInEditor;

internal sealed class OpenLaneInEditorCommandHandler(LaneGitService lanes, EditorLauncher launcher, IPathRules pathRules)
    : ICommandHandler<OpenLaneInEditorCommand>
{
    public async ValueTask<Unit> Handle(OpenLaneInEditorCommand command, CancellationToken cancellationToken)
    {
        var target = await lanes.ResolveAsync(command.RepositoryId, command.LaneId, cancellationToken);
        string? file = null;
        if (!string.IsNullOrWhiteSpace(command.Path))
        {
            var root = Path.GetFullPath(target.WorktreePath);
            file = Path.GetFullPath(Path.Combine(root, command.Path));
            if (Path.IsPathRooted(command.Path) || !pathRules.IsSameOrUnder(file, root))
            {
                throw new LaneGitUnavailableException("The file must be inside the lane's worktree.");
            }
        }

        await launcher.OpenAsync(target.WorktreePath, file, cancellationToken);
        return Unit.Value;
    }
}
