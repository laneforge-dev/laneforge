namespace Laneforge.Core.Store.Options;

[OptionsValidator]
[SingletonService(typeof(IValidateOptions<StoreOptions>))]
internal sealed partial class StoreOptionsValidator : IValidateOptions<StoreOptions>;
