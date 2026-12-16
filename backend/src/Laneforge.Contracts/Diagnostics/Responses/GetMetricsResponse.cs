using Laneforge.Contracts.Diagnostics.Models;

namespace Laneforge.Contracts.Diagnostics.Responses;

public sealed record GetMetricsResponse(DateTimeOffset CapturedAt, IReadOnlyList<MetricValue> Metrics);
