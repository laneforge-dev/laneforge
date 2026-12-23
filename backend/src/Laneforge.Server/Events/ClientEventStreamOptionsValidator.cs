namespace Laneforge.Server.Events;

[SingletonService(typeof(IValidateOptions<ClientEventStreamOptions>))]
internal sealed class ClientEventStreamOptionsValidator : IValidateOptions<ClientEventStreamOptions>
{
    public ValidateOptionsResult Validate(string? name, ClientEventStreamOptions options)
    {
        if (options.Heartbeat < ClientEventStreamOptions.MinHeartbeat || options.Heartbeat > ClientEventStreamOptions.MaxHeartbeat)
        {
            return ValidateOptionsResult.Fail(
                $"{nameof(ClientEventStreamOptions.Heartbeat)} must be between {ClientEventStreamOptions.MinHeartbeat} and {ClientEventStreamOptions.MaxHeartbeat}.");
        }

        return options.FollowUpDelay > TimeSpan.Zero && options.FollowUpDelay <= options.Heartbeat
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(
                $"{nameof(ClientEventStreamOptions.FollowUpDelay)} must be above zero and at most {nameof(ClientEventStreamOptions.Heartbeat)}.");
    }
}
