using System.Collections;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Linq.Expressions;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Persistence.Errors;
using SQLite.Framework;
using SQLite.Framework.Enums;
using SQLite.Framework.Exceptions;

namespace Laneforge.App.Persistence.Store;

internal class StoreSet<[DynamicallyAccessedMembers(StoreSetMembers.Entity)] TEntity>(SQLiteTable<TEntity> table, StoreChanges changes)
    : StoreTableWriter, IStoreSet<TEntity>
    where TEntity : class
{
    protected SQLiteTable<TEntity> Table { get; } = table;

    public IQueryable<TEntity> Query => Table;

    public Type ElementType => ((IQueryable<TEntity>)Table).ElementType;

    public Expression Expression => ((IQueryable<TEntity>)Table).Expression;

    public IQueryProvider Provider => ((IQueryable<TEntity>)Table).Provider;

    public void Add(TEntity entity) => changes.Add(new StoreChange(StoreChangeKind.Insert, this, entity));

    public Task<bool> AddIfMissingAsync(TEntity entity, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        changes.ThrowIfReadOnly();
        try
        {
            return Task.FromResult(Table.AddOrUpdate(entity, SQLiteConflict.Ignore) > 0);
        }
        catch (SQLiteException exception)
        {
            throw StoreErrors.Translate(exception);
        }
    }

    public void Update(TEntity entity) => changes.Add(new StoreChange(StoreChangeKind.Update, this, entity));

    public void Remove(TEntity entity) => changes.Add(new StoreChange(StoreChangeKind.Delete, this, entity));

    public override void Apply(StoreChangeKind kind, object entity)
    {
        var typed = (TEntity)entity;
        switch (kind)
        {
            case StoreChangeKind.Insert:
                Insert(typed);
                break;
            case StoreChangeKind.Update:
                Table.Update(typed);
                break;
            case StoreChangeKind.Delete:
                Table.Remove(typed);
                break;
            default:
                throw new UnreachableException();
        }
    }

    public IEnumerator<TEntity> GetEnumerator() => ((IEnumerable<TEntity>)Table).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    protected virtual void Insert(TEntity entity) => Table.Add(entity);
}
