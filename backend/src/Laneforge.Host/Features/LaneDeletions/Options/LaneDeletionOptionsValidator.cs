namespace Laneforge.Host.Features.LaneDeletions.Options;

[OptionsValidator]
[SingletonService(typeof(IValidateOptions<LaneDeletionOptions>))]
internal sealed partial class LaneDeletionOptionsValidator : IValidateOptions<LaneDeletionOptions>;
