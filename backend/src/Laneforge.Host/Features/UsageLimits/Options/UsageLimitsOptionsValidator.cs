namespace Laneforge.Host.Features.UsageLimits.Options;

[OptionsValidator]
[SingletonService(typeof(IValidateOptions<UsageLimitsOptions>))]
internal sealed partial class UsageLimitsOptionsValidator : IValidateOptions<UsageLimitsOptions>;
