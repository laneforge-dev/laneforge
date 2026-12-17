namespace Laneforge.Agents.Models.Hooks;

public sealed record HookSpec(bool Supported, TimeSpan Timeout, bool IsWait, bool WritesSessionFile);
