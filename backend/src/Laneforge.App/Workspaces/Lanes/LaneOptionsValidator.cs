namespace Laneforge.App.Workspaces.Lanes;

[SingletonService(typeof(IValidateOptions<LaneOptions>))]
internal sealed class LaneOptionsValidator : IValidateOptions<LaneOptions>
{
    public ValidateOptionsResult Validate(string? name, LaneOptions options) =>
        string.IsNullOrWhiteSpace(options.BranchPrefix)
            ? ValidateOptionsResult.Fail($"{nameof(LaneOptions.BranchPrefix)} cannot be empty.")
            : ValidateOptionsResult.Success;
}
