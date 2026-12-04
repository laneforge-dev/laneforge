namespace Laneforge.Core.Abstraction.Store;

internal interface IStoreSet<TEntity> : IQueryable<TEntity>
    where TEntity : class
{
    void Add(TEntity entity);

    void Update(TEntity entity);

    void Remove(TEntity entity);
}
