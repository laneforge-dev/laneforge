using System.Text.Json;

namespace Laneforge.Agents.Codex.Parsing;

internal readonly record struct CodexImageGenerationData(string Status, string? RevisedPrompt, JsonElement Failure);
