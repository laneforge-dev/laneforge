namespace Laneforge.Agents.Common.Processes;

internal sealed record AgentProcessStart(
    string Executable,
    IReadOnlyList<string> Arguments,
    string? WorkingDirectory,
    IReadOnlyDictionary<string, string?> Environment);
