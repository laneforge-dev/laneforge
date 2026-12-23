namespace Laneforge.Agents.Abstraction.Observed;

internal interface IObservedState
{
    string? SessionId { get; }
    string? Cwd { get; }
    string? Title { get; }
    string? Branch { get; }
    string? Model { get; }
    double? TotalCost { get; }
    void Reset();
}
