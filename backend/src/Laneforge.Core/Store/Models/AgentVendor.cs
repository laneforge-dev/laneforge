using Laneforge.Generators;

namespace Laneforge.Core.Store.Models;

[EnumText]
internal enum AgentVendor
{
    [Text("claude-code")]
    ClaudeCode,
    [Text("codex")]
    Codex
}
