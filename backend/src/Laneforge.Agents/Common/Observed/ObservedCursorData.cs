namespace Laneforge.Agents.Common.Observed;

internal sealed record ObservedCursorData<TState>(long Offset, string BoundaryHash, TState State);
