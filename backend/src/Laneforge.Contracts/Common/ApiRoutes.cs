namespace Laneforge.Contracts.Common;

public static class ApiRoutes
{
    private const string Base = "/api";

    public static class Health
    {
        public const string Status = $"{Base}/health";
    }

    public static class Diagnostics
    {
        public const string Metrics = $"{Base}/diagnostics/metrics";
    }

    public static class Repositories
    {
        private const string Root = $"{Base}/repos";

        public const string Collection = Root;
        public const string Initialize = $"{Root}/initialize";
        public const string Discover = $"{Root}/discover";
        public const string ById = $"{Root}/{{repositoryId}}";
        public const string Lanes = $"{Root}/{{repositoryId}}/lanes";
        public const string Branches = $"{Root}/{{repositoryId}}/branches";
        public const string Radar = $"{Root}/{{repositoryId}}/radar";
        public const string LaneById = $"{Root}/{{repositoryId}}/lanes/{{laneId}}";
        public const string LaneArchive = $"{LaneById}/archive";
        public const string LaneUnarchive = $"{LaneById}/unarchive";
        public const string LaneDiff = $"{Root}/{{repositoryId}}/lanes/{{laneId}}/diff";
        public const string LaneFile = $"{Root}/{{repositoryId}}/lanes/{{laneId}}/file";
        public const string LaneHistory = $"{Root}/{{repositoryId}}/lanes/{{laneId}}/history";
        public const string LaneCommitFile = $"{Root}/{{repositoryId}}/lanes/{{laneId}}/commits/{{sha}}/file";
        public const string LaneStashFile = $"{Root}/{{repositoryId}}/lanes/{{laneId}}/stashes/{{sha}}/file";
        public const string LaneGit = $"{Root}/{{repositoryId}}/lanes/{{laneId}}/git";
        public const string LaneGitCommit = $"{LaneGit}/commit";
        public const string LaneGitDiscard = $"{LaneGit}/discard";
        public const string LaneGitPush = $"{LaneGit}/push";
        public const string LaneGitPull = $"{LaneGit}/pull";
        public const string LaneGitUpdate = $"{LaneGit}/update";
        public const string LaneGitMergeAbort = $"{LaneGit}/merge/abort";
        public const string LaneGitMergeLocally = $"{LaneGit}/merge-locally";
        public const string LanePullRequest = $"{Root}/{{repositoryId}}/lanes/{{laneId}}/pull-request";
        public const string LanePullRequestMerge = $"{LanePullRequest}/merge";
        public const string LaneOpenInEditor = $"{Root}/{{repositoryId}}/lanes/{{laneId}}/open-in-editor";
        public const string LaneDeletion = $"{Root}/{{repositoryId}}/lanes/{{laneId}}/deletion";
        public const string Labels = $"{Root}/{{repositoryId}}/labels";
        public const string TaskPrefixes = $"{Root}/{{repositoryId}}/task-prefixes";
        public const string TaskPrefixDefault = $"{TaskPrefixes}/default";
        public const string TaskPrefixById = $"{TaskPrefixes}/{{prefix}}";
        public const string Issues = $"{Root}/{{repositoryId}}/issues";
        public const string IssuesImport = $"{Root}/{{repositoryId}}/issues/import";
    }

    public static class Tasks
    {
        private const string Root = $"{Base}/tasks";

        public const string Collection = Root;
        public const string Archived = $"{Root}/archived";
        public const string Trash = $"{Root}/trash";
        public const string IssueRepositories = $"{Root}/issue-repositories";
        public const string ById = $"{Root}/{{taskId}}";
        public const string Move = $"{ById}/move";
        public const string Archive = $"{ById}/archive";
        public const string Unarchive = $"{ById}/unarchive";
        public const string Delete = $"{ById}/delete";
        public const string Restore = $"{ById}/restore";
        public const string Lanes = $"{ById}/lanes";
        public const string LaneById = $"{ById}/lanes/{{laneId}}";
        public const string StartLane = $"{ById}/start-lane";
        public const string CheckItem = $"{ById}/check-item";
        public const string Attachments = $"{ById}/attachments";
        public const string AttachmentById = $"{ById}/attachments/{{attachmentId}}";
        public const string AttachmentContent = $"{ById}/attachments/{{attachmentId}}/content";
        public const string RefreshFromIssue = $"{ById}/refresh-from-issue";
        public const string Issue = $"{ById}/issue";
    }

    public static class Labels
    {
        public const string ById = $"{Base}/labels/{{labelId}}";
    }

    public static class AgentTask
    {
        private const string Root = $"{Base}/agent";

        public const string Current = $"{Root}/task";
        public const string CheckItem = $"{Root}/task/check-item";
        public const string Collection = $"{Root}/tasks";
        public const string Attachments = $"{Root}/task/attachments";
    }

    public static class Agents
    {
        private const string Root = $"{Base}/agents";

        public const string Collection = Root;
        public const string ById = $"{Root}/{{agentId}}";
        public const string Messages = $"{Root}/{{agentId}}/messages";
        public const string QueuedMessage = $"{Root}/{{agentId}}/messages/{{messageId}}";
        public const string Stop = $"{Root}/{{agentId}}/stop";
        public const string Interrupt = $"{Root}/{{agentId}}/interrupt";
        public const string Continue = $"{Root}/{{agentId}}/continue";
        public const string Clear = $"{Root}/{{agentId}}/clear";
        public const string Mode = $"{Root}/{{agentId}}/mode";
        public const string Model = $"{Root}/{{agentId}}/model";
        public const string Events = $"{Root}/{{agentId}}/events";
        public const string Archive = $"{Root}/{{agentId}}/archive";
        public const string Unarchive = $"{Root}/{{agentId}}/unarchive";
        public const string Read = $"{Root}/{{agentId}}/read";
        public const string Attachment = $"{Root}/{{agentId}}/attachments/{{attachmentId}}";
        public const string Media = $"{Root}/{{agentId}}/media";
        public const string MediaContent = $"{Root}/{{agentId}}/media/{{mediaId}}/content";
        public const string MediaOpen = $"{Root}/{{agentId}}/media/{{mediaId}}/open";
        public const string MediaReveal = $"{Root}/{{agentId}}/media/{{mediaId}}/reveal";
    }

    public static class SessionImports
    {
        public const string Collection = $"{Base}/session-imports";
        public const string DetailsByAgent = $"{Collection}/{{agentId}}/{{externalSessionId}}";
    }

    public static class Attachments
    {
        private const string Root = $"{Base}/attachments";

        public const string Collection = Root;
        public const string ById = $"{Root}/{{attachmentId}}";
    }

    public static class Costs
    {
        public const string Lanes = $"{Base}/costs/lanes";
    }

    public static class AgentCatalog
    {
        private const string Root = $"{Base}/agent-catalog";

        public const string Collection = Root;
        public const string Check = $"{Root}/{{agentId}}/check";
        public const string Hooks = $"{Root}/{{agentId}}/hooks";
        public const string Models = $"{Root}/models";
        public const string ModelsRefresh = $"{Root}/models/refresh";

        public static string CheckFor(string agentId) => $"{Root}/{agentId}/check";

        public static string HooksFor(string agentId) => $"{Root}/{agentId}/hooks";
    }

    public static class UsageLimits
    {
        public const string Collection = $"{Base}/usage-limits";
        public const string Refresh = $"{Base}/usage-limits/refresh";
    }

    public static class PendingInputs
    {
        private const string Root = $"{Base}/pending-inputs";

        public const string Collection = Root;
        public const string Answer = $"{Root}/{{pendingInputId}}/answer";
        public const string Dismiss = $"{Root}/{{pendingInputId}}/dismiss";
    }

    public static class Settings
    {
        public const string Root = $"{Base}/settings";
        public const string Editors = $"{Root}/editors";
    }

    public static class Hooks
    {
        private const string Root = $"{Base}/hooks";
        public const string ByAgent = $"{Root}/{{agentId}}/{{hookKind}}";

        public static string For(string agentId, string hookKind) => $"{Root}/{agentId}/{hookKind}";
    }

    public static class Live
    {
        public const string LauncherByAgent = $"{Base}/live/{{agentId}}/launcher";

        public static string Launcher(string agentId) => $"{Base}/live/{agentId}/launcher";
    }

    public static class Events
    {
        public const string Stream = $"{Base}/events";
    }
}
