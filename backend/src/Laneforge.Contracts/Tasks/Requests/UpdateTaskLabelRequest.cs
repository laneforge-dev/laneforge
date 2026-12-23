namespace Laneforge.Contracts.Tasks.Requests;

public sealed record UpdateTaskLabelRequest(string? Name = null, string? Color = null);
