namespace Laneforge.App.Workspaces.Radar;

[SingletonService(typeof(IValidateOptions<RadarOptions>))]
internal sealed class RadarOptionsValidator : IValidateOptions<RadarOptions>
{
    public ValidateOptionsResult Validate(string? name, RadarOptions options)
    {
        var failures = new List<string>();
        if (options.FallbackInterval < RadarOptions.MinFallbackInterval || options.FallbackInterval > RadarOptions.MaxFallbackInterval)
        {
            failures.Add($"{nameof(RadarOptions.FallbackInterval)} must be between {RadarOptions.MinFallbackInterval} and {RadarOptions.MaxFallbackInterval}.");
        }

        if (options.WatchDebounce < TimeSpan.Zero || options.WatchDebounce > RadarOptions.MaxWatchDebounce)
        {
            failures.Add($"{nameof(RadarOptions.WatchDebounce)} must be between 0 and {RadarOptions.MaxWatchDebounce}.");
        }

        if (options.ReadParallelism < 1 || options.ReadParallelism > RadarOptions.MaxReadParallelism)
        {
            failures.Add($"{nameof(RadarOptions.ReadParallelism)} must be between 1 and {RadarOptions.MaxReadParallelism}.");
        }

        if (options.WatcherBufferSize is < 4096 or > 1048576)
        {
            failures.Add($"{nameof(RadarOptions.WatcherBufferSize)} must be between 4096 and 1048576.");
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}
