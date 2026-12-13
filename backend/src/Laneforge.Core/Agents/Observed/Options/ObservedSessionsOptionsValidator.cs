namespace Laneforge.Core.Agents.Observed.Options;

[OptionsValidator]
[SingletonService(typeof(IValidateOptions<ObservedSessionsOptions>))]
internal sealed partial class ObservedSessionsOptionsValidator : IValidateOptions<ObservedSessionsOptions>;
