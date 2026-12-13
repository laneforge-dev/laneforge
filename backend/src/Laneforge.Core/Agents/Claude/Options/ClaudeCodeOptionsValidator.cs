namespace Laneforge.Core.Agents.Claude;

[OptionsValidator]
[SingletonService(typeof(IValidateOptions<ClaudeCodeOptions>))]
internal sealed partial class ClaudeCodeOptionsValidator : IValidateOptions<ClaudeCodeOptions>;
