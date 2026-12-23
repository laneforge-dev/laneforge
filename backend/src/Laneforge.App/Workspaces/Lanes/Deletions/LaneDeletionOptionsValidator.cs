namespace Laneforge.App.Workspaces.Lanes.Deletions;

[SingletonService(typeof(IValidateOptions<LaneDeletionOptions>))]
internal sealed class LaneDeletionOptionsValidator : IValidateOptions<LaneDeletionOptions>
{
    public ValidateOptionsResult Validate(string? name, LaneDeletionOptions options)
    {
        var failures = new List<string>();
        if (options.CheckInterval < LaneDeletionOptions.MinCheckInterval || options.CheckInterval > LaneDeletionOptions.MaxInterval)
        {
            failures.Add($"{nameof(LaneDeletionOptions.CheckInterval)} must be between {LaneDeletionOptions.MinCheckInterval} and {LaneDeletionOptions.MaxInterval}.");
        }

        if (options.QuietWindow < TimeSpan.Zero || options.QuietWindow > LaneDeletionOptions.MaxInterval)
        {
            failures.Add($"{nameof(LaneDeletionOptions.QuietWindow)} must be between 0 and {LaneDeletionOptions.MaxInterval}.");
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}
