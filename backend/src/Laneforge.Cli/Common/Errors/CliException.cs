using Laneforge.Core.Abstraction.Common;

namespace Laneforge.Cli.Common.Errors;

internal abstract class CliException(string message) : Exception(message), ILaneforgeException;
