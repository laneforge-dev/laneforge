namespace Laneforge.Host.Features.Health.Options;

[OptionsValidator]
[SingletonService(typeof(IValidateOptions<HealthOptions>))]
internal sealed partial class HealthOptionsValidator : IValidateOptions<HealthOptions>;
