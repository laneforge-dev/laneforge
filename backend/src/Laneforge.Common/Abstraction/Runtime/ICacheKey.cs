using Laneforge.Common.Runtime;

namespace Laneforge.Common.Abstraction.Runtime;

public interface ICacheKey
{
    RuntimeCacheOptions Options { get; }
}
