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

        if (options.CacheSizeKibibytes is < StoreOptions.MinCacheSizeKibibytes or > StoreOptions.MaxCacheSizeKibibytes)
        {
            failures.Add($"{nameof(StoreOptions.CacheSizeKibibytes)} must be between {StoreOptions.MinCacheSizeKibibytes} and {StoreOptions.MaxCacheSizeKibibytes}.");
        }

        if (options.MmapSizeBytes is < 0 or > StoreOptions.MaxMmapSizeBytes)
        {
            failures.Add($"{nameof(StoreOptions.MmapSizeBytes)} must be between 0 and {StoreOptions.MaxMmapSizeBytes}.");
        }

        if (options.JournalSizeLimitBytes is < StoreOptions.MinJournalSizeLimitBytes or > StoreOptions.MaxJournalSizeLimitBytes)
        {
            failures.Add($"{nameof(StoreOptions.JournalSizeLimitBytes)} must be between {StoreOptions.MinJournalSizeLimitBytes} and {StoreOptions.MaxJournalSizeLimitBytes}.");
        }

        if (options.OptimizeInterval < StoreOptions.MinOptimizeInterval || options.OptimizeInterval > StoreOptions.MaxOptimizeInterval)
        {
            failures.Add($"{nameof(StoreOptions.OptimizeInterval)} must be between {StoreOptions.MinOptimizeInterval} and {StoreOptions.MaxOptimizeInterval}.");
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}
