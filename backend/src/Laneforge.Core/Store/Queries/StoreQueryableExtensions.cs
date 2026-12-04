using System.Diagnostics.CodeAnalysis;
using System.Linq.Expressions;
using Laneforge.Core.Store.Sqlite;
using Laneforge.Core.Store.Sqlite.Sets;
using SQLite.Framework.Extensions;

namespace Laneforge.Core.Store.Queries;

internal static class StoreQueryableExtensions
{
    private const DynamicallyAccessedMemberTypes EntityMembers =
        DynamicallyAccessedMemberTypes.PublicProperties | DynamicallyAccessedMemberTypes.PublicConstructors;

    public static async Task<IReadOnlyList<TEntity>> ToListAsync<[DynamicallyAccessedMembers(EntityMembers)] TEntity>(
        this IQueryable<TEntity> source,
        CancellationToken cancellationToken)
        where TEntity : class =>
        await AsyncQueryableExtensions.ToListAsync(Unwrap(source), cancellationToken).Guarded();

    public static Task<TEntity?> FirstOrDefaultAsync<[DynamicallyAccessedMembers(EntityMembers)] TEntity>(
        this IQueryable<TEntity> source,
        Expression<Func<TEntity, bool>> predicate,
        CancellationToken cancellationToken)
        where TEntity : class =>
        AsyncQueryableExtensions.FirstOrDefaultAsync(Unwrap(source), predicate, cancellationToken).Guarded();

    public static Task<TEntity?> FirstOrDefaultAsync<[DynamicallyAccessedMembers(EntityMembers)] TEntity>(
        this IQueryable<TEntity> source,
        CancellationToken cancellationToken)
        where TEntity : class =>
        AsyncQueryableExtensions.FirstOrDefaultAsync(Unwrap(source), cancellationToken).Guarded();

    public static Task<bool> AnyAsync<[DynamicallyAccessedMembers(EntityMembers)] TEntity>(
        this IQueryable<TEntity> source,
        Expression<Func<TEntity, bool>> predicate,
        CancellationToken cancellationToken)
        where TEntity : class =>
        AsyncQueryableExtensions.AnyAsync(Unwrap(source), predicate, cancellationToken).Guarded();

    public static Task<int> ExecuteDeleteAsync<[DynamicallyAccessedMembers(EntityMembers)] TEntity>(
        this IQueryable<TEntity> source,
        CancellationToken cancellationToken)
        where TEntity : class =>
        AsyncQueryableExtensions.ExecuteDeleteAsync(Unwrap(source), cancellationToken).Guarded();

    private static IQueryable<TEntity> Unwrap<[DynamicallyAccessedMembers(EntityMembers)] TEntity>(IQueryable<TEntity> source)
        where TEntity : class =>
        source is StoreSet<TEntity> set ? set.Query : source;
}
