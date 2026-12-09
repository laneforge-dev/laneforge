using Laneforge.Core.Media.Models;

namespace Laneforge.Core.Media.Events;

internal sealed record SessionMediaChanged(SessionMedia Media) : IEvent;
