namespace Laneforge.App.Costs.Insights;

internal readonly record struct SessionActivityKey(Guid SessionId, long LastSequence);
