namespace Laneforge.Server.Sidecar;

[SingletonService(typeof(IValidateOptions<SidecarOptions>))]
internal sealed class SidecarOptionsValidator : IValidateOptions<SidecarOptions>
{
    public ValidateOptionsResult Validate(string? name, SidecarOptions options) =>
        options.AllowedOrigins is { Length: > 0 }
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail($"{nameof(SidecarOptions.AllowedOrigins)} must contain at least one origin.");
}
