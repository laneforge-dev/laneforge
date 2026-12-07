namespace Laneforge.Host.Features.UsageLimits.Endpoints.RefreshUsageLimits;

[SingletonService(typeof(IValidator<RefreshUsageLimitsCommand>))]
internal sealed class RefreshUsageLimitsCommandValidator : Validator<RefreshUsageLimitsCommand>
{
    public override void Validate(RefreshUsageLimitsCommand command, ValidationErrors errors) =>
        errors.Require(
            command.Provider is not { } provider || ValidationRules.IsDefined(provider),
            "provider",
            "Provider must be ClaudeCode or Codex.");
}
