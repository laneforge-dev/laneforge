namespace Laneforge.Common.Abstraction.Runtime;

public interface ICacheKey<TValue> : ICacheKey
{
    static virtual long SizeOf(TValue value) => 0;
}
