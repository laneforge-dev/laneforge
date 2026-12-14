namespace Laneforge.Agents.Models.Observed;

public sealed record ObservedSessionDetails(ObservedSessionHead Head, string? Model, double? TotalCostUsd, int PromptCount);
