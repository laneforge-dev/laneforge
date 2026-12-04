using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Linq.Expressions;
using SQLite.Framework;

namespace Laneforge.Core.Store.Sqlite.Sets;

internal class StoreSet<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties | DynamicallyAccessedMemberTypes.PublicConstructors)] TEntity>(
    SQLiteTable<TEntity> table,
    StoreChangeTracker changes) : IStoreSet<TEntity>
    where TEntity : class
{
    protected SQLiteTable<TEntity> Table { get; } = table;

    public IQueryable<TEntity> Query => Table;

    public Type ElementType => ((IQueryable<TEntity>)Table).ElementType;

    public Expression Expression => ((IQueryable<TEntity>)Table).Expression;

    public IQueryProvider Provider => ((IQueryable<TEntity>)Table).Provider;

    public void Add(TEntity entity) => changes.Enqueue(() => Insert(entity));

    public void Update(TEntity entity) => changes.Enqueue(() => Write(entity));

    public void Remove(TEntity entity) => changes.Enqueue(() => Table.Remove(entity));

    public IEnumerator<TEntity> GetEnumerator() => ((IEnumerable<TEntity>)Table).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    protected virtual void Insert(TEntity entity) => Table.Add(entity);

    protected virtual void Write(TEntity entity) => Table.Update(entity);
}
