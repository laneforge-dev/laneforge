using System.Text.Json;

namespace Laneforge.Agents.Codex.Parsing;

internal readonly record struct CodexCommandData(int? ExitCode, long? DurationMs, JsonElement Actions, bool HasActions);
