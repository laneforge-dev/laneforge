using System.Globalization;
using Laneforge.Agents.Abstraction;
using Laneforge.Agents.Models.Identity;
using Laneforge.App.Abstraction.Validation;
using Laneforge.App.Mediator;

namespace Laneforge.App.Settings.Update;

internal sealed class UpdateSettingsValidator(IAgentFactory agents) : IValidator<UpdateSettingsCommand>
{
    public void Validate(UpdateSettingsCommand command, ref ValidationErrors errors)
    {
        errors.Require(
            AgentModes.All.Contains(command.DefaultMode),
            nameof(command.DefaultMode),
            ValidationTexts.NotAllowed("Default mode", AgentModes.All));
        errors.Require(
            command.PreferredAgent is not { } preferred || Find(preferred) is not null,
            nameof(command.PreferredAgent),
            ValidationTexts.Unknown("Preferred agent", command.PreferredAgent));

        var paths = command.Agents ?? [];
        for (var index = 0; index < paths.Count; index++)
        {
            var path = paths[index];
            var agent = Find(path.AgentId);
            if (!errors.Require(agent is not null, Field(index, "agentId"), ValidationTexts.Unknown("Agent", path.AgentId)))
            {
                continue;
            }

            errors.Require(
                EmptyOrExistingFile(path.ExecutablePath),
                Field(index, "executablePath"),
                ValidationTexts.FileNotFound(agent!.Descriptor.DisplayName));
        }
    }

    private IAgent? Find(string agentId)
    {
        var all = agents.All;
        for (var index = 0; index < all.Count; index++)
        {
            if (all[index].Descriptor.Id.Value == agentId)
            {
                return all[index];
            }
        }

        return null;
    }

    private static string Field(int index, string name) =>
        string.Create(CultureInfo.InvariantCulture, $"agents[{index}].{name}");

    private static bool EmptyOrExistingFile(string? path) =>
        string.IsNullOrWhiteSpace(path) || (Path.IsPathFullyQualified(path.Trim()) && File.Exists(path.Trim()));
}
