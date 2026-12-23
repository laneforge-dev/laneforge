namespace Laneforge.App.Costs.UsageLimits;

[SingletonService(typeof(IValidateOptions<UsageLimitsOptions>))]
internal sealed class UsageLimitsOptionsValidator : IValidateOptions<UsageLimitsOptions>
{
    public static readonly TimeSpan OneSecond = TimeSpan.FromSeconds(1);
    public static readonly TimeSpan OneHour = TimeSpan.FromHours(1);
    public static readonly TimeSpan OneDay = TimeSpan.FromDays(1);
    public static readonly TimeSpan OneWeek = TimeSpan.FromDays(7);
    public static readonly TimeSpan FiveMinutes = TimeSpan.FromMinutes(5);

    public ValidateOptionsResult Validate(string? name, UsageLimitsOptions options)
    {
        var failures = new List<string>();
        Check(failures, nameof(UsageLimitsOptions.RefreshInterval), options.RefreshInterval, OneSecond, OneDay);
        Check(failures, nameof(UsageLimitsOptions.MaximumBackoff), options.MaximumBackoff, OneSecond, OneWeek);
        Check(failures, nameof(UsageLimitsOptions.ManualRefreshThrottle), options.ManualRefreshThrottle, TimeSpan.Zero, OneHour);
        Check(failures, nameof(UsageLimitsOptions.StaleAfter), options.StaleAfter, TimeSpan.Zero, OneWeek);
        Check(failures, nameof(UsageLimitsOptions.CheckInterval), options.CheckInterval, OneSecond, OneDay);
        Check(failures, nameof(UsageLimitsOptions.ManualRefreshTimeout), options.ManualRefreshTimeout, OneSecond, FiveMinutes);
        Check(failures, nameof(UsageLimitsOptions.ResetRefreshDelay), options.ResetRefreshDelay, TimeSpan.Zero, OneHour);
        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }

    private static void Check(List<string> failures, string name, TimeSpan value, TimeSpan minimum, TimeSpan maximum)
    {
        if (value < minimum || value > maximum)
        {
            failures.Add($"{name} must be between {minimum} and {maximum}.");
        }
    }
}
