namespace Laneforge.Agents.Claude.Permissions;

internal sealed record ClaudePermissionDescription(PendingInputAction Action, string? Detail);
