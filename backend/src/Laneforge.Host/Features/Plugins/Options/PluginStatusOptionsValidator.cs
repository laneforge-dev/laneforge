namespace Laneforge.Host.Features.Plugins.Options;

[OptionsValidator]
[SingletonService(typeof(IValidateOptions<PluginStatusOptions>))]
internal sealed partial class PluginStatusOptionsValidator : IValidateOptions<PluginStatusOptions>;
