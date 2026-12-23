using System.Globalization;
using Laneforge.Agents.Abstraction;
using Laneforge.Agents.Models.Identity;
using Laneforge.App.Abstraction.Validation;
using Laneforge.App.Mediator;
using Laneforge.App.Sessions.Models;
using Laneforge.Agents.Models.Catalog;

namespace Laneforge.App.Settings.Update;

internal sealed class UpdateSettingsValidator(IAgentFactory agents) : IValidator<UpdateSettingsCommand>
{
    public void Validate(UpdateSettingsCommand command, ref ValidationErrors errors)
    {
        errors.Require(
            command.DefaultMode is not { } mode || AgentModes.All.Contains(mode),
            nameof(command.DefaultMode),
            ValidationTexts.NotAllowed("Default mode", AgentModes.All));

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

        ValidateModels(command, ref errors);
    }

    private void ValidateModels(UpdateSettingsCommand command, ref ValidationErrors errors)
    {
        var models = command.AgentModels ?? [];
        for (var index = 0; index < models.Count; index++)
        {
            var choice = models[index];
            errors.Require(Find(choice.AgentId) is not null, ModelField(index, "agentId"), ValidationTexts.Unknown("Agent", choice.AgentId));
            errors.Require(
                choice.Model is null || choice.Model.Length <= SessionModelRules.MaximumModelLength,
                ModelField(index, "model"),
                ValidationTexts.LengthOutOfRange("Model", 0, SessionModelRules.MaximumModelLength));
            errors.Require(
                string.IsNullOrWhiteSpace(choice.Effort) || AgentEfforts.IsKnown(choice.Effort.Trim()),
                ModelField(index, "effort"),
                ValidationTexts.NotAllowed("Effort", AgentEfforts.All));
        }
    }

    private static string ModelField(int index, string name) =>
        string.Create(CultureInfo.InvariantCulture, $"agentModels[{index}].{name}");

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
