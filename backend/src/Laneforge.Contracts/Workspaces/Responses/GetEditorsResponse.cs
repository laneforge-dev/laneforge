using Laneforge.Contracts.Workspaces.Models;

namespace Laneforge.Contracts.Workspaces.Responses;

public sealed record GetEditorsResponse(IReadOnlyList<EditorContract> Editors);
