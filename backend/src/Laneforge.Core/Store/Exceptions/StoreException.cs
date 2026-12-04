namespace Laneforge.Core.Store.Exceptions;

internal sealed class StoreException(string message, Exception innerException) : Exception(message, innerException);
