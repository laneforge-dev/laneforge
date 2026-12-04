namespace Laneforge.Contracts.Features.LiveSessions.Models;

public sealed record ClaudeLauncherContract(string Phase, string SessionId, Guid LaunchId, int Pid);
