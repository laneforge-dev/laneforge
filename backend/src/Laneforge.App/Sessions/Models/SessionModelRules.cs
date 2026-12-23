using Laneforge.Agents.Models.Catalog;
using Laneforge.App.Abstraction.Validation;
using Laneforge.App.Mediator;

namespace Laneforge.App.Sessions.Models;

internal static class SessionModelRules
{
    public const int MaximumModelLength = 200;

    public static void Validate(string? model, string? effort, ref ValidationErrors errors)
    {
        errors.Require(
            model is null || (!string.IsNullOrWhiteSpace(model) && model.Length <= MaximumModelLength),
            "Model",
            ValidationTexts.LengthOutOfRange("Model", 1, MaximumModelLength));
        errors.Require(
            effort is null || AgentEfforts.IsKnown(effort),
            "Effort",
            ValidationTexts.NotAllowed("Effort", AgentEfforts.All));
    }
}
