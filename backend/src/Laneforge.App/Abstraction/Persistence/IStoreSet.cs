namespace Laneforge.App.Abstraction.Persistence;

internal interface IStoreSet<TEntity> : IQueryable<TEntity>
    where TEntity : class
{
    void Add(TEntity entity);

    Task<bool> AddIfMissingAsync(TEntity entity, CancellationToken cancellationToken);

    void Update(TEntity entity);

    void Remove(TEntity entity);
}
