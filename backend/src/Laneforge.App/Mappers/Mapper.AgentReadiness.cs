using Laneforge.Agents.Models.Installation;
using Laneforge.Contracts.AgentCatalog.Models;

namespace Laneforge.App.Mappers;

internal static partial class Mapper
{
    public static AgentReadinessContract Map(AgentReadiness readiness)
    {
        var warnings = new AgentReadinessWarningContract[readiness.Warnings.Count];
        for (var index = 0; index < warnings.Length; index++)
        {
            var warning = readiness.Warnings[index];
            warnings[index] = new AgentReadinessWarningContract(Map(warning.Kind), Map(warning.Message));
        }

        return new AgentReadinessContract(
            Map(readiness.State),
            readiness.FailedStep is { } step ? Map(step) : null,
            Map(readiness.Message),
            readiness.ExecutablePath,
            readiness.Version,
            warnings,
            readiness.CheckedAt);
    }
}
