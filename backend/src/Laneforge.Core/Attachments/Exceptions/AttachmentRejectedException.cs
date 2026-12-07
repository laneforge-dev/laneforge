using Laneforge.Core.Abstraction.Common;

namespace Laneforge.Core.Attachments.Exceptions;

internal sealed class AttachmentRejectedException(string message) : Exception(message), ILaneforgeException;
