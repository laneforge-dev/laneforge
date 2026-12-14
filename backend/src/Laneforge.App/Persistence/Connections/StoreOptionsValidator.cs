namespace Laneforge.App.Persistence.Connections;

[SingletonService(typeof(IValidateOptions<StoreOptions>))]
internal sealed class StoreOptionsValidator : IValidateOptions<StoreOptions>
{
    public ValidateOptionsResult Validate(string? name, StoreOptions options)
    {
        var failures = new List<string>();
        if (options.MaxIdleConnections is < 1 or > 64)
        {
            failures.Add($"{nameof(StoreOptions.MaxIdleConnections)} must be between 1 and 64.");
        }

        if (options.BusyTimeout < StoreOptions.MinBusyTimeout || options.BusyTimeout > StoreOptions.MaxBusyTimeout)
        {
            failures.Add($"{nameof(StoreOptions.BusyTimeout)} must be between {StoreOptions.MinBusyTimeout} and {StoreOptions.MaxBusyTimeout}.");
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}
