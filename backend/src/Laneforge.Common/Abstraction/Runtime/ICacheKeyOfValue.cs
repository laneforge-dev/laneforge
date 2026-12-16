namespace Laneforge.Common.Abstraction.Runtime;

public interface ICacheKey<TValue> : ICacheKey
{
    long SizeOf(TValue value) => 0;
}
