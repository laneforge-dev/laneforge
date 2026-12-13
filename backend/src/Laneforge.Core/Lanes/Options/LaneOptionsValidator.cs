namespace Laneforge.Core.Lanes.Options;

[OptionsValidator]
[SingletonService(typeof(IValidateOptions<LaneOptions>))]
internal sealed partial class LaneOptionsValidator : IValidateOptions<LaneOptions>;
