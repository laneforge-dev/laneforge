namespace Laneforge.Contracts.Tasks.Requests;

public sealed record ImportIssuesRequest(IReadOnlyList<int>? Numbers);
