namespace Laneforge.Contracts.Common;

public static class ApiRoutes
{
    private const string Base = "/api";

    public static class Health
    {
        public const string Status = $"{Base}/health";
    }

    public static class Repositories
    {
        private const string Root = $"{Base}/repos";

        public const string Collection = Root;
        public const string ById = $"{Root}/{{repositoryId}}";
        public const string Lanes = $"{Root}/{{repositoryId}}/lanes";
        public const string Branches = $"{Root}/{{repositoryId}}/branches";
        public const string Radar = $"{Root}/{{repositoryId}}/radar";
        public const string LaneById = $"{Root}/{{repositoryId}}/lanes/{{laneId}}";
        public const string LaneDiff = $"{Root}/{{repositoryId}}/lanes/{{laneId}}/diff";
        public const string LaneFile = $"{Root}/{{repositoryId}}/lanes/{{laneId}}/file";
        public const string LaneHistory = $"{Root}/{{repositoryId}}/lanes/{{laneId}}/history";
        public const string LaneCommitFile = $"{Root}/{{repositoryId}}/lanes/{{laneId}}/commits/{{sha}}/file";
        public const string LaneStashFile = $"{Root}/{{repositoryId}}/lanes/{{laneId}}/stashes/{{sha}}/file";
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
        public const string Events = $"{Root}/{{agentId}}/events";
        public const string PullRequest = $"{Root}/{{agentId}}/pull-request";
        public const string Archive = $"{Root}/{{agentId}}/archive";
        public const string Unarchive = $"{Root}/{{agentId}}/unarchive";
        public const string Read = $"{Root}/{{agentId}}/read";
        public const string Attachment = $"{Root}/{{agentId}}/attachments/{{attachmentId}}";
        public const string Media = $"{Root}/{{agentId}}/media";
        public const string MediaContent = $"{Root}/{{agentId}}/media/{{mediaId}}/content";
        public const string MediaOpen = $"{Root}/{{agentId}}/media/{{mediaId}}/open";
        public const string MediaReveal = $"{Root}/{{agentId}}/media/{{mediaId}}/reveal";
    }

    public static class Attachments
    {
        private const string Root = $"{Base}/attachments";

        public const string Collection = Root;
        public const string ById = $"{Root}/{{attachmentId}}";
    }

    public static class Costs
    {
        public const string Summary = $"{Base}/costs";
        public const string Budgets = $"{Base}/costs/budgets";
        public const string ApplyInsight = $"{Base}/costs/insights/{{kind}}/apply";
    }

    public static class UsageLimits
    {
        public const string Collection = $"{Base}/usage-limits";
        public const string Refresh = $"{Base}/usage-limits/refresh";
    }

    public static class Plugins
    {
        public const string Collection = $"{Base}/plugins";
        public const string Recheck = $"{Base}/plugins/recheck";
        public const string Install = $"{Base}/plugins/install";
        public const string Remove = $"{Base}/plugins/remove";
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
        public const string Tools = $"{Root}/tools";
    }

    public static class Hooks
    {
        public const string Root = $"{Base}/hooks";
        public const string CliAgents = $"{Root}/cli/agents";

        private const string ClaudeCode = $"{Root}/claude-code";
        private const string Codex = $"{Root}/codex";

        public const string ClaudeCodeSessionStart = $"{ClaudeCode}/session-start";
        public const string ClaudeCodeStop = $"{ClaudeCode}/stop";
        public const string ClaudeCodeWait = $"{ClaudeCode}/wait";
        public const string ClaudeCodeLauncher = $"{ClaudeCode}/launcher";
        public const string ClaudeCodePendingInput = $"{ClaudeCode}/pending-input";
        public const string ClaudeCodePreToolUse = $"{ClaudeCode}/pre-tool-use";
        public const string ClaudeCodeSessionEnd = $"{ClaudeCode}/session-end";
        public const string CodexSessionStart = $"{Codex}/session-start";
        public const string CodexStop = $"{Codex}/stop";
        public const string CodexSessionEnd = $"{Codex}/session-end";
        public const string ShareFile = $"{Root}/share";
    }

    public static class Events
    {
        public const string Stream = $"{Base}/events";
    }
}
