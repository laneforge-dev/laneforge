namespace Laneforge.Core.Store.Exceptions;

internal sealed class StoreConflictException(string message, Exception innerException) : Exception(message, innerException);
