using Microsoft.Extensions.Options;

namespace Laneforge.Common.Processes;

[OptionsValidator]
[SingletonService(typeof(IValidateOptions<ProcessOptions>))]
internal sealed partial class ProcessOptionsValidator : IValidateOptions<ProcessOptions>;
