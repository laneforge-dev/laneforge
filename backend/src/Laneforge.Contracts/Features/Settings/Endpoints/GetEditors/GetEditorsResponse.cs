using Laneforge.Contracts.Features.Settings.Models;

namespace Laneforge.Contracts.Features.Settings.Endpoints.GetEditors;

public sealed record GetEditorsResponse(IReadOnlyList<EditorContract> Editors);
