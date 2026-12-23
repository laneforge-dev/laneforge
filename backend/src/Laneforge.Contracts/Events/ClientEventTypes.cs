namespace Laneforge.Contracts.Events;

public static class ClientEventTypes
{
    public const string Ready = "ready";
    public const string Resync = "resync";
    public const string RadarUpdated = "radar.updated";
    public const string RepositoryAdded = "repository.added";
    public const string RepositoryRemoved = "repository.removed";
    public const string AgentEvent = "agent.event";
    public const string AgentEventsAppended = "agent.events-appended";
    public const string AgentUpdated = "agent.updated";
    public const string AgentMediaUpdated = "agent.media-updated";
    public const string AgentDeleted = "agent.deleted";
    public const string AgentMessageUpdated = "agent.message-updated";
    public const string PendingInputUpdated = "pending-input.updated";
    public const string UsageLimitsUpdated = "usage-limits.updated";
    public const string AgentAvailabilityChanged = "agent.availability-changed";
    public const string SettingsChanged = "settings.changed";
    public const string TaskUpdated = "task.updated";
    public const string TaskRemoved = "task.removed";
}
