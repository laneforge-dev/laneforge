namespace Laneforge.Agents.Claude.Sessions;

internal sealed record ClaudePendingPermission(PendingInputKind Kind, ReadOnlyMemory<byte> Input, ReadOnlyMemory<byte> Suggestions);
