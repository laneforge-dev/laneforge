using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Attachments;
using Laneforge.App.Persistence;
using Laneforge.App.Tasks.Attachments;
using Laneforge.App.Tasks.Exceptions;
using Laneforge.Common.Abstraction.Paths;
using Laneforge.Contracts.Tasks.Models;
using Mediator;

namespace Laneforge.App.Tasks.Agent.Attach;

internal sealed class AttachAgentTaskFileHandler(AgentTaskResolver resolver, ILaneforgeStore store, IPathRules paths, TaskAttachmentAdder adder)
    : ICommandHandler<AttachAgentTaskFileCommand, TaskContract>
{
    public async ValueTask<TaskContract> Handle(AttachAgentTaskFileCommand command, CancellationToken cancellationToken)
    {
        var context = await resolver.ResolveWithTaskAsync(command.Caller, cancellationToken);
        var lane = await store.Lanes.FirstOrDefaultAsync(row => row.Id == context.Session.LaneId, cancellationToken);
        var root = lane?.WorktreePath is { Length: > 0 } worktree ? worktree : context.Session.Cwd;
        var realFile = Resolve(root, command.Path!);
        var name = Path.GetFileName(command.Path!);
        await using var content = new FileStream(realFile, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 1, FileOptions.Asynchronous);
        if (content.Length > AttachmentLimits.MaxFileBytes)
        {
            throw AttachmentRejectedException.TooLarge(AttachmentFileNames.Sanitize(name));
        }

        var added = await adder.AddAsync(context.Task!.Id, name, null, content, context.Session.Id, command.Inline, cancellationToken);
        return added.Task;
    }

    private string Resolve(string root, string path)
    {
        var realRoot = RealPath.TryResolve(root);
        var realFile = RealPath.TryResolve(Path.Combine(root, path));
        if (realRoot is null || realFile is null || !paths.IsSameOrUnder(realFile, realRoot) || paths.AreSame(realFile, realRoot))
        {
            throw new TaskAttachmentPathOutsideLaneException(path);
        }

        return File.Exists(realFile) ? realFile : throw new TaskAttachmentFileNotFoundException(path);
    }
}
