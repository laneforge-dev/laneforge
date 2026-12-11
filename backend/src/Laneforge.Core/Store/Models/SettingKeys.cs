namespace Laneforge.Core.Store.Models;

internal static class SettingKeys
{
    public const string DefaultAgentMode = "agents.defaultMode";
    public const string ClaudeExecutablePath = "agents.claudePath";
    public const string CodexExecutablePath = "agents.codexPath";
    public const string DailyBudget = "costs.dailyBudget";
    public const string WeeklyBudget = "costs.weeklyBudget";
    public const string MonthlyBudget = "costs.monthlyBudget";
    public const string AgentBudget = "costs.agentBudget";
    public const string BudgetWarnAtPercent = "costs.warnAtPercent";
    public const string BudgetAtLimit = "costs.atLimit";
    public const string PreferredVendor = "agents.preferredVendor";
    public const string ConciseResponses = "agents.conciseResponses";
    public const string CompactCommandOutput = "agents.compactCommandOutput";
    public const string Editor = "tools.editor";
    public const string DiscoverSessions = "agents.discoverSessions";
    public const string SessionRepositoriesAttached = "migrations.sessionRepositoriesAttached";
}
