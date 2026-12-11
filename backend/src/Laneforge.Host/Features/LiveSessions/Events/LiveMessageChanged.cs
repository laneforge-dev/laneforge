using Laneforge.Host.Features.LiveSessions.Models;

namespace Laneforge.Host.Features.LiveSessions.Events;

internal sealed record LiveMessageChanged(QueuedLiveMessage Message, LiveMessageState State, DateTimeOffset UpdatedAt) : IEvent;
