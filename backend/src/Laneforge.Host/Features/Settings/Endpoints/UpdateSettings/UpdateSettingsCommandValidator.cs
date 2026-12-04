namespace Laneforge.Host.Features.Settings.Endpoints.UpdateSettings;

[SingletonService(typeof(IValidator<UpdateSettingsCommand>))]
internal sealed class UpdateSettingsCommandValidator : Validator<UpdateSettingsCommand>
{
    public override void Validate(UpdateSettingsCommand command, ValidationErrors errors)
    {
        errors.Require(
            AgentModes.All.Contains(command.DefaultMode),
            nameof(command.DefaultMode),
            $"Default mode must be one of: {string.Join(", ", AgentModes.All)}.");

        errors.Require(
            command.PreferredVendor is not { } vendor || ValidationRules.IsDefined(vendor),
            nameof(command.PreferredVendor),
            "Preferred vendor is unknown.");

        errors.Require(
            BeEmptyOrExistingFile(command.ClaudePath),
            nameof(command.ClaudePath),
            "Claude path must be an absolute path to an existing file.");

        errors.Require(
            BeEmptyOrExistingFile(command.CodexPath),
            nameof(command.CodexPath),
            "Codex path must be an absolute path to an existing file.");
    }

    private static bool BeEmptyOrExistingFile(string? path) =>
        string.IsNullOrWhiteSpace(path) || (Path.IsPathFullyQualified(path.Trim()) && File.Exists(path.Trim()));
}
