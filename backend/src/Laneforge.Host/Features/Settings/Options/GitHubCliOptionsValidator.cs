namespace Laneforge.Host.Features.Settings.Options;

[OptionsValidator]
[SingletonService(typeof(IValidateOptions<GitHubCliOptions>))]
internal sealed partial class GitHubCliOptionsValidator : IValidateOptions<GitHubCliOptions>;
