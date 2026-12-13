namespace Laneforge.Host.Features.Radar.Options;

[OptionsValidator]
[SingletonService(typeof(IValidateOptions<RadarOptions>))]
internal sealed partial class RadarOptionsValidator : IValidateOptions<RadarOptions>;
