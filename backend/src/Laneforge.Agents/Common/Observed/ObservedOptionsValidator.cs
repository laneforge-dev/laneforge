namespace Laneforge.Agents.Common.Observed;

[SingletonService(typeof(IValidateOptions<ObservedOptions>))]
internal sealed class ObservedOptionsValidator : IValidateOptions<ObservedOptions>
{
    public ValidateOptionsResult Validate(string? name, ObservedOptions options)
    {
        List<string> failures = [];
        if (options.MaxAge <= TimeSpan.Zero || options.ImportMaxAge <= TimeSpan.Zero)
        {
            failures.Add("MaxAge and ImportMaxAge must be positive.");
        }

        if (options.ChunkBytes < 1024 || options.MaxReadBytes < options.ChunkBytes)
        {
            failures.Add("ChunkBytes must be at least 1024 and not larger than MaxReadBytes.");
        }

        if (options.MaxLineBytes < options.ChunkBytes)
        {
            failures.Add("MaxLineBytes must not be smaller than ChunkBytes.");
        }

        if (options.HeadReadBytes <= 0 || options.HeadReadMaxBytes < options.HeadReadBytes || options.TailReadBytes <= 0 || options.DetailsReadMaxBytes <= 0)
        {
            failures.Add("Head, tail and details read sizes must be positive and HeadReadMaxBytes must not be smaller than HeadReadBytes.");
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}
