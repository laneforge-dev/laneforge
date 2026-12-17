using System.Diagnostics.CodeAnalysis;
using System.Linq.Expressions;
using Laneforge.App.Persistence.Errors;
using Laneforge.App.Persistence.Store;
using SQLite.Framework.Extensions;

namespace Laneforge.App.Persistence;

internal static class StoreSetExtensions
{
    public static async Task<IReadOnlyList<TEntity>> ToListAsync<[DynamicallyAccessedMembers(StoreSetMembers.Entity)] TEntity>(
        this IQueryable<TEntity> source,
        CancellationToken cancellationToken)
        where TEntity : class =>
        await AsyncQueryableExtensions.ToListAsync(Unwrap(source), cancellationToken).Guarded();

    public static Task<TEntity?> FirstOrDefaultAsync<[DynamicallyAccessedMembers(StoreSetMembers.Entity)] TEntity>(
        this IQueryable<TEntity> source,
        Expression<Func<TEntity, bool>> predicate,
        CancellationToken cancellationToken)
        where TEntity : class =>
        AsyncQueryableExtensions.FirstOrDefaultAsync(Unwrap(source), predicate, cancellationToken).Guarded();

    public static Task<TEntity?> FirstOrDefaultAsync<[DynamicallyAccessedMembers(StoreSetMembers.Entity)] TEntity>(
        this IQueryable<TEntity> source,
        CancellationToken cancellationToken)
        where TEntity : class =>
        AsyncQueryableExtensions.FirstOrDefaultAsync(Unwrap(source), cancellationToken).Guarded();

    public static Task<TValue> FirstValueOrDefaultAsync<[DynamicallyAccessedMembers(StoreSetMembers.Entity)] TValue>(
        this IQueryable<TValue> source,
        CancellationToken cancellationToken)
        where TValue : struct =>
        AsyncQueryableExtensions.FirstOrDefaultAsync(source, cancellationToken).Guarded();

    public static Task<bool> AnyAsync<[DynamicallyAccessedMembers(StoreSetMembers.Entity)] TEntity>(
        this IQueryable<TEntity> source,
        Expression<Func<TEntity, bool>> predicate,
        CancellationToken cancellationToken)
        where TEntity : class =>
        AsyncQueryableExtensions.AnyAsync(Unwrap(source), predicate, cancellationToken).Guarded();

    public static Task<int> CountAsync<[DynamicallyAccessedMembers(StoreSetMembers.Entity)] TEntity>(
        this IQueryable<TEntity> source,
        CancellationToken cancellationToken)
        where TEntity : class =>
        AsyncQueryableExtensions.CountAsync(Unwrap(source), cancellationToken).Guarded();

    public static Task<int> ExecuteDeleteAsync<[DynamicallyAccessedMembers(StoreSetMembers.Entity)] TEntity>(
        this IQueryable<TEntity> source,
        CancellationToken cancellationToken)
        where TEntity : class =>
        AsyncQueryableExtensions.ExecuteDeleteAsync(Unwrap(source), cancellationToken).Guarded();

    public static Task<int> ExecuteUpdateAsync<[DynamicallyAccessedMembers(StoreSetMembers.Entity)] TEntity, TValue>(
        this IQueryable<TEntity> source,
        Expression<Func<TEntity, TValue>> property,
        TValue value,
        CancellationToken cancellationToken)
        where TEntity : class =>
        AsyncQueryableExtensions.ExecuteUpdateAsync(Unwrap(source), set => set.Set(property, value), cancellationToken).Guarded();

    private static IQueryable<TEntity> Unwrap<[DynamicallyAccessedMembers(StoreSetMembers.Entity)] TEntity>(IQueryable<TEntity> source)
        where TEntity : class =>
        source is StoreSet<TEntity> set ? set.Query : source;
}
