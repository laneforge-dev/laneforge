using Laneforge.Agents.Models.PendingInputs;
using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.App.Mappers;

internal static partial class Mapper
{
    private static PendingInputResolutionContract Map(PendingInputResolution resolution) =>
        new(
            Map(resolution.Kind),
            Map(resolution.Action),
            resolution.ToolName,
            resolution.Subject,
            resolution.Answer is { } answer ? Map(answer.Decision) : null,
            resolution.Answer?.Message,
            resolution.Answer?.PlanMode,
            resolution.Answer?.Answers);
}
