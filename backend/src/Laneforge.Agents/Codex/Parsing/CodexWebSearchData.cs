using System.Text.Json;

namespace Laneforge.Agents.Codex.Parsing;

internal readonly record struct CodexWebSearchData(string? Query, JsonElement Action);
