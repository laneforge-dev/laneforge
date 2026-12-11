namespace Laneforge.Contracts.Features.Events.Models;

public static class ServerEventTypes
{
    public const string Ready = "ready";
    public const string RadarUpdated = "radar.updated";
    public const string AgentEvent = "agent.event";
    public const string AgentUpdated = "agent.updated";
    public const string AgentMediaUpdated = "agent.media-updated";
    public const string AgentDeleted = "agent.deleted";
    public const string AgentMessageUpdated = "agent.message-updated";
    public const string PendingInputUpdated = "pending-input.updated";
    public const string UsageLimitsUpdated = "usage-limits.updated";
    public const string PluginsUpdated = "plugins.updated";
}
