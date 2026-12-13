namespace Laneforge.Host.Common.Composition.Options;

[OptionsValidator]
[SingletonService(typeof(IValidateOptions<SidecarOptions>))]
internal sealed partial class SidecarOptionsValidator : IValidateOptions<SidecarOptions>;
