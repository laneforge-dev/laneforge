using Laneforge.Core.Abstraction.Common;

namespace Laneforge.Core.Agents.Codex;

internal sealed class CodexHookTrustException(string message)
    : Exception($"Codex hook trust failed: {message}"), ILaneforgeException;
