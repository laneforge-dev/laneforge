namespace Laneforge.Server.Health;

[OptionsValidator]
[SingletonService(typeof(IValidateOptions<HealthOptions>))]
internal sealed partial class HealthOptionsValidator : IValidateOptions<HealthOptions>;
