using Laneforge.Contracts.Features.LiveSessions.Models;

namespace Laneforge.Host.Features.LiveSessions.Endpoints.ClaudeLauncher;

internal sealed record ClaudeCodeLauncherCommand(ClaudeLauncherContract Input) : ICommand<string>;
