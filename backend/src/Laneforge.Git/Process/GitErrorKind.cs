namespace Laneforge.Git.Process;

internal enum GitErrorKind
{
    Unknown,
    NotARepository,
    RevisionNotFound,
    PathNotFound,
    LockContention,
    LocalChanges,
    BranchExists,
    BranchInUse,
    WorktreeDirty,
    RemoteUnavailable,
    PushRejected,
    HookRejected
}
