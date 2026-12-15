namespace Laneforge.Contracts.Costs.Models;

public sealed record CostPeriodTotalsContract(DateTimeOffset From, DateTimeOffset To, double TotalUsd, long Tokens);
