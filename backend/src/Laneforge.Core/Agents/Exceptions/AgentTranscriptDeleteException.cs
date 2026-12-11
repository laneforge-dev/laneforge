using Laneforge.Core.Abstraction.Common;

namespace Laneforge.Core.Agents.Exceptions;

internal sealed class AgentTranscriptDeleteException(string message, Exception? innerException = null)
    : Exception(message, innerException), ILaneforgeException;
