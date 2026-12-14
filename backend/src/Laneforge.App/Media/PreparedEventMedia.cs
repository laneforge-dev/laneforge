using Laneforge.Agents.Models.Events;

namespace Laneforge.App.Media;

internal sealed record PreparedEventMedia(IReadOnlyList<IReadOnlyList<AgentMediaCapture>> PerEvent);
