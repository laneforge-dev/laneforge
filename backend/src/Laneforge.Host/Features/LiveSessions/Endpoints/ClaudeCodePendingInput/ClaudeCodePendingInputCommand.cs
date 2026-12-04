using Laneforge.Contracts.Features.LiveSessions.Models;

namespace Laneforge.Host.Features.LiveSessions.Endpoints.ClaudeCodePendingInput;

internal sealed record ClaudeCodePendingInputCommand(ClaudePendingInputHookContract Input) : ICommand<string?>;
