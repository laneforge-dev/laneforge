using Laneforge.Contracts.Features.LiveSessions.Models;

namespace Laneforge.Host.Features.LiveSessions.Endpoints.ClaudeCodeLauncher;

internal sealed record ClaudeCodeLauncherCommand(ClaudeLauncherContract Input) : ICommand<string>;
