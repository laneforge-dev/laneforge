using Laneforge.Contracts.Tasks.Models;

namespace Laneforge.Contracts.Tasks.Responses;

public sealed record TaskPageResponse(IReadOnlyList<TaskContract> Items, string? NextCursor);
