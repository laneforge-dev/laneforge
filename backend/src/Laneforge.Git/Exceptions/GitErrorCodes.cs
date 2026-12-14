namespace Laneforge.Git.Exceptions;

public static class GitErrorCodes
{
    public const string CommandFailed = "Git.CommandFailed";
    public const string RevisionNotFound = "Git.RevisionNotFound";
    public const string PathNotFound = "Git.PathNotFound";
    public const string Unavailable = "Git.Unavailable";
    public const string OperationInProgress = "LaneGit.MergeInProgress";
    public const string UndoBlocked = "Git.UndoBlocked";
    public const string NotTransactional = "Git.NotTransactional";
    public const string LockTimeout = "Git.LockTimeout";
    public const string RepositoryPathNotFound = "Repository.PathNotFound";
    public const string RepositoryNotGit = "Repository.NotGitRepository";
    public const string RepositoryBare = "Repository.BareNotSupported";
    public const string RepositoryBaseBranchNotFound = "Repository.BaseBranchNotFound";
    public const string RepositoryAlreadyGit = "Repository.AlreadyGitRepository";
    public const string GitHubUnavailable = "GitHub.Unavailable";
    public const string GitHubCommandFailed = "GitHub.CommandFailed";
    public const string PullRequestNotFound = "PullRequest.NotFound";
    public const string LocalChanges = "Git.LocalChanges";
    public const string MergeBlocked = "Git.MergeBlocked";
    public const string NoUpstream = "Git.NoUpstream";
    public const string NoRemote = "Git.NoRemote";
    public const string PushRejected = "Git.PushRejected";
    public const string RemoteUnavailable = "Git.RemoteUnavailable";
    public const string BranchExists = "Git.BranchExists";
    public const string BranchInUse = "Git.BranchInUse";
    public const string WorktreeDirty = "Git.WorktreeDirty";
    public const string HookRejected = "Git.HookRejected";
    public const string PathOutsideWorktree = "Git.PathOutsideWorktree";
    public const string FinalizeBlocked = "Git.FinalizeBlocked";
}
