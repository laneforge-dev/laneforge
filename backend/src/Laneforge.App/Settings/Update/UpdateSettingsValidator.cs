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
            $"Default mode must be one of: {string.Join(", ", AgentModes.All)}.");
        errors.Require(
            command.PreferredAgent is not { } preferred || Find(preferred) is not null,
            nameof(command.PreferredAgent),
            $"Preferred agent '{command.PreferredAgent}' is unknown.");

        var paths = command.Agents ?? [];
        for (var index = 0; index < paths.Count; index++)
        {
            var path = paths[index];
            var agent = Find(path.AgentId);
            if (!errors.Require(agent is not null, Field(index, "agentId"), $"Agent '{path.AgentId}' is unknown."))
            {
                continue;
            }

            errors.Require(
                EmptyOrExistingFile(path.ExecutablePath),
                Field(index, "executablePath"),
                $"{agent!.Descriptor.DisplayName} path must be an absolute path to an existing file.");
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
