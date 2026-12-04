using Laneforge.Cli.Common.Errors;

namespace Laneforge.Cli.Common.Host;

internal sealed class HostNotRunningException() : CliException("Laneforge is not running.");
