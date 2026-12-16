namespace Laneforge.App.Sessions.PendingInputs.Prune;

[SingletonService(typeof(IValidateOptions<PendingInputPruneOptions>))]
internal sealed class PendingInputPruneOptionsValidator : IValidateOptions<PendingInputPruneOptions>
{
    public ValidateOptionsResult Validate(string? name, PendingInputPruneOptions options)
    {
        var failures = new List<string>();
        if (options.KeepResolved < PendingInputPruneOptions.MinKeepResolved || options.KeepResolved > PendingInputPruneOptions.MaxKeepResolved)
        {
            failures.Add($"{nameof(PendingInputPruneOptions.KeepResolved)} must be between {PendingInputPruneOptions.MinKeepResolved} and {PendingInputPruneOptions.MaxKeepResolved}.");
        }

        if (options.BatchSize is < PendingInputPruneOptions.MinBatchSize or > PendingInputPruneOptions.MaxBatchSize)
        {
            failures.Add($"{nameof(PendingInputPruneOptions.BatchSize)} must be between {PendingInputPruneOptions.MinBatchSize} and {PendingInputPruneOptions.MaxBatchSize}.");
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}
