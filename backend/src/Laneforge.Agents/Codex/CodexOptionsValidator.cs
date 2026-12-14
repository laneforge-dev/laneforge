namespace Laneforge.Agents.Codex;

[SingletonService(typeof(IValidateOptions<CodexOptions>))]
internal sealed class CodexOptionsValidator : IValidateOptions<CodexOptions>
{
    public ValidateOptionsResult Validate(string? name, CodexOptions options)
    {
        List<string> failures = [];
        if (options.StopTimeout < TimeSpan.FromSeconds(1) || options.StopTimeout > TimeSpan.FromMinutes(5))
        {
            failures.Add("StopTimeout must be between 1 second and 5 minutes.");
        }

        if (options.RequestTimeout < TimeSpan.FromSeconds(1) || options.RequestTimeout > TimeSpan.FromMinutes(10))
        {
            failures.Add("RequestTimeout must be between 1 second and 10 minutes.");
        }

        if (options.DaemonConnectTimeout < TimeSpan.FromMilliseconds(100) || options.DaemonConnectTimeout > TimeSpan.FromMinutes(1))
        {
            failures.Add("DaemonConnectTimeout must be between 100 milliseconds and 1 minute.");
        }

        if (options.DaemonStatusLifetime < TimeSpan.Zero || options.DaemonStatusLifetime > TimeSpan.FromHours(1))
        {
            failures.Add("DaemonStatusLifetime must be between 0 and 1 hour.");
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}
