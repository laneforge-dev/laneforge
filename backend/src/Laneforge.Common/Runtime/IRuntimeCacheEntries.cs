namespace Laneforge.Common.Runtime;

internal interface IRuntimeCacheEntries<in TKey> where TKey : notnull
{
    bool Invalidate(TKey key);
    void Clear();
}
