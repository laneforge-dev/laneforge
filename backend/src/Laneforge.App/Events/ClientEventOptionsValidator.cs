namespace Laneforge.App.Events;

[OptionsValidator]
[SingletonService(typeof(IValidateOptions<ClientEventOptions>))]
internal sealed partial class ClientEventOptionsValidator : IValidateOptions<ClientEventOptions>;
