namespace Laneforge.Contracts.Common;

public static class ErrorCodes
{
    public const string ValidationFailed = "Validation.Failed";
    public const string Unauthorized = "Authorization.Unauthorized";
    public const string InvalidHost = "Request.InvalidHost";
    public const string InvalidRequest = "Request.Invalid";
    public const string UnexpectedError = "Server.UnexpectedError";
    public const string RepositoryNotFound = "Repository.NotFound";
    public const string RepositoryPathNotFound = "Repository.PathNotFound";
    public const string RepositoryNotGit = "Repository.NotGitRepository";
    public const string RepositoryBare = "Repository.BareNotSupported";
    public const string RepositoryBaseBranchNotFound = "Repository.BaseBranchNotFound";
    public const string LaneNotFound = "Lane.NotFound";
    public const string LaneFileNotFound = "Lane.FileNotFound";
    public const string LaneRevisionNotFound = "Lane.RevisionNotFound";
    public const string RadarUnavailable = "Radar.Unavailable";
    public const string LaneAlreadyExists = "Lane.AlreadyExists";
    public const string LaneInvalidName = "Lane.InvalidName";
    public const string LaneNotRemovable = "Lane.NotRemovable";
    public const string AgentNotFound = "Agent.NotFound";
    public const string AgentNotManaged = "Agent.NotManaged";
    public const string AgentNotResumable = "Agent.NotResumable";
    public const string AgentAlreadyManaged = "Agent.AlreadyManaged";
    public const string AgentSessionActive = "Agent.SessionActive";
    public const string AgentVendorNotSupported = "Agent.VendorNotSupported";
    public const string AgentExecutableNotFound = "Agent.ExecutableNotFound";
    public const string AgentStartFailed = "Agent.StartFailed";
    public const string AgentMessageNotFound = "Agent.MessageNotFound";
    public const string AgentArchiveActive = "Agent.ArchiveActive";
    public const string PullRequestConfirmationRequired = "PullRequest.ConfirmationRequired";
    public const string PullRequestLaneUnavailable = "PullRequest.LaneUnavailable";
    public const string PullRequestWorkingTreeDirty = "PullRequest.WorkingTreeDirty";
    public const string PullRequestBranchInvalid = "PullRequest.BranchInvalid";
    public const string PullRequestNoCommits = "PullRequest.NoCommits";
    public const string PullRequestRemoteUnavailable = "PullRequest.RemoteUnavailable";
    public const string PullRequestBaseBranchUnavailable = "PullRequest.BaseBranchUnavailable";
    public const string PullRequestGitHubCliUnavailable = "PullRequest.GitHubCliUnavailable";
    public const string PullRequestGitHubAuthenticationRequired = "PullRequest.GitHubAuthenticationRequired";
    public const string PullRequestPushFailed = "PullRequest.PushFailed";
    public const string PullRequestCreateFailed = "PullRequest.CreateFailed";
    public const string HookWaitSuperseded = "Hook.WaitSuperseded";
    public const string BudgetExceeded = "Budget.Exceeded";
    public const string CostInsightNotApplicable = "CostInsight.NotApplicable";
    public const string PendingInputNotFound = "PendingInput.NotFound";
    public const string PendingInputResolved = "PendingInput.Resolved";
    public const string PendingInputNotDismissable = "PendingInput.NotDismissable";
}
