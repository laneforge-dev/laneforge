namespace Laneforge.Host.Features.LiveSessions.Options;

[OptionsValidator]
[SingletonService(typeof(IValidateOptions<LiveSessionOptions>))]
internal sealed partial class LiveSessionOptionsValidator : IValidateOptions<LiveSessionOptions>;
