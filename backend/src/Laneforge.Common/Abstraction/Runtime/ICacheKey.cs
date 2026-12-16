using Laneforge.Common.Runtime;

namespace Laneforge.Common.Abstraction.Runtime;

public interface ICacheKey
{
    static abstract RuntimeCacheOptions Options { get; }
}
