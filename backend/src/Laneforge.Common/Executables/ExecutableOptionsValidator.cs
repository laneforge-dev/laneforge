using Microsoft.Extensions.Options;

namespace Laneforge.Common.Executables;

[SingletonService(typeof(IValidateOptions<ExecutableOptions>))]
internal sealed class ExecutableOptionsValidator : IValidateOptions<ExecutableOptions>
{
    public ValidateOptionsResult Validate(string? name, ExecutableOptions options) =>
        options.HitLifetime > TimeSpan.Zero && options.MissLifetime > TimeSpan.Zero && options.LoginShellTimeout > TimeSpan.Zero
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail("Executable cache and shell timeouts must be positive.");
}
