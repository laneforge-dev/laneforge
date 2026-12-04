using System.Text.Json;

namespace Laneforge.Core.Agents.ClaudeCode;

internal sealed record ClaudePendingPermission(PendingInputKind Kind, JsonElement Input, JsonElement Suggestions);
