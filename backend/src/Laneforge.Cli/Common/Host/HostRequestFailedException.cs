using Laneforge.Cli.Common.Errors;

namespace Laneforge.Cli.Common.Host;

internal sealed class HostRequestFailedException(string message) : CliException(message);
