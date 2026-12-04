namespace Laneforge.Core.Common;

[SingletonService(typeof(TimeProvider))]
internal sealed class SystemTimeProvider : TimeProvider;
