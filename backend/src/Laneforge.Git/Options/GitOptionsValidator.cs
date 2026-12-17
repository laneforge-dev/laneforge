namespace Laneforge.Git.Options;

[SingletonService(typeof(IValidateOptions<GitOptions>))]
internal sealed class GitOptionsValidator : IValidateOptions<GitOptions>
{
    private static readonly TimeSpan OneSecond = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan OneMinute = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan OneHour = TimeSpan.FromHours(1);

    public ValidateOptionsResult Validate(string? name, GitOptions options)
    {
        List<string> failures = [];
        Check(failures, nameof(GitOptions.CommandTimeout), options.CommandTimeout, OneSecond, OneHour);
        Check(failures, nameof(GitOptions.NetworkTimeout), options.NetworkTimeout, OneSecond, OneHour);
        Check(failures, nameof(GitOptions.ProbeTimeout), options.ProbeTimeout, OneSecond, OneMinute);
        foreach (var delay in options.LockRetryDelays)
        {
            if (delay < TimeSpan.Zero || delay > OneMinute)
            {
                failures.Add($"{nameof(GitOptions.LockRetryDelays)} must be between 00:00:00 and 00:01:00.");
                break;
            }
        }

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
