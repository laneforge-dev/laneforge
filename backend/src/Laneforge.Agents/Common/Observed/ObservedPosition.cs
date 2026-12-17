namespace Laneforge.Agents.Common.Observed;

internal readonly record struct ObservedPosition(long Offset, string BoundaryHash)
{
    public static readonly ObservedPosition Start = new(0, string.Empty);
}
