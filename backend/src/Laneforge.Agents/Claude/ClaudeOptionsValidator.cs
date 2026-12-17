namespace Laneforge.Agents.Claude;

[SingletonService(typeof(IValidateOptions<ClaudeOptions>))]
internal sealed class ClaudeOptionsValidator : IValidateOptions<ClaudeOptions>
{
    public ValidateOptionsResult Validate(string? name, ClaudeOptions options)
    {
        List<string> failures = [];
        if (options.StopTimeout < TimeSpan.FromSeconds(1) || options.StopTimeout > TimeSpan.FromMinutes(5))
        {
            failures.Add("StopTimeout must be between 1 second and 5 minutes.");
        }

        if (options.UsageTimeout < TimeSpan.FromSeconds(1) || options.UsageTimeout > TimeSpan.FromMinutes(10))
        {
            failures.Add("UsageTimeout must be between 1 second and 10 minutes.");
        }

        if (options.ProbeTimeout < TimeSpan.FromMilliseconds(100) || options.ProbeTimeout > TimeSpan.FromMinutes(1))
        {
            failures.Add("ProbeTimeout must be between 100 milliseconds and 1 minute.");
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}
