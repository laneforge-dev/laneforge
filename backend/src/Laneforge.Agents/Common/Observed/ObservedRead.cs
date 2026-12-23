namespace Laneforge.Agents.Common.Observed;

internal readonly record struct ObservedRead(ObservedPosition Next, bool Restarted, bool HasMore);
