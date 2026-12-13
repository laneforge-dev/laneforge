using System.Text.Json;

namespace Laneforge.Core.Agents.Claude;

internal sealed record ClaudePendingPermission(PendingInputKind Kind, JsonElement Input, JsonElement Suggestions);
