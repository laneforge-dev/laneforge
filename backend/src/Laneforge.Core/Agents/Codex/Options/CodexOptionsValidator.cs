namespace Laneforge.Core.Agents.Codex;

[OptionsValidator]
[SingletonService(typeof(IValidateOptions<CodexOptions>))]
internal sealed partial class CodexOptionsValidator : IValidateOptions<CodexOptions>;
