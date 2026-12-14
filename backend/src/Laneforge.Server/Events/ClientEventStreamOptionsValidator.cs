namespace Laneforge.Server.Events;

[SingletonService(typeof(IValidateOptions<ClientEventStreamOptions>))]
internal sealed class ClientEventStreamOptionsValidator : IValidateOptions<ClientEventStreamOptions>
{
    public ValidateOptionsResult Validate(string? name, ClientEventStreamOptions options) =>
        options.Heartbeat >= ClientEventStreamOptions.MinHeartbeat && options.Heartbeat <= ClientEventStreamOptions.MaxHeartbeat
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(
                $"{nameof(ClientEventStreamOptions.Heartbeat)} must be between {ClientEventStreamOptions.MinHeartbeat} and {ClientEventStreamOptions.MaxHeartbeat}.");
}
