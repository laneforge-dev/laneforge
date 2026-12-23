using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Common.Runtime;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Testing.Hosting;

public sealed class BeforeWaitRuntimeFactory(IRuntimeFactory inner, Func<Task> beforeWait) : IRuntimeFactory
{
    public static void Register(IServiceCollection services, Func<Task> beforeWait)
    {
        var implementation = services.Last(service => service.ServiceType == typeof(IRuntimeFactory)).ImplementationType!;
        services.AddSingleton<IRuntimeFactory>(provider =>
            new BeforeWaitRuntimeFactory((IRuntimeFactory)ActivatorUtilities.CreateInstance(provider, implementation), beforeWait));
    }

    public IPendingWaiters<TKey, TResult> CreateWaiters<TKey, TResult>(IEqualityComparer<TKey>? comparer = null) where TKey : notnull =>
        new Waiters<TKey, TResult>(inner.CreateWaiters<TKey, TResult>(comparer), beforeWait);

    private sealed class Waiters<TKey, TResult>(IPendingWaiters<TKey, TResult> inner, Func<Task> beforeWait) : IPendingWaiters<TKey, TResult> where TKey : notnull
    {
        public Task<PendingWait<TResult>> WaitAsync(TKey key, TimeSpan timeout, CancellationToken cancellationToken)
        {
            Task.Run(beforeWait, cancellationToken).GetAwaiter().GetResult();
            return inner.WaitAsync(key, timeout, cancellationToken);
        }

        public bool TryResolve(TKey key, TResult result) => inner.TryResolve(key, result);

        public bool TryCancel(TKey key) => inner.TryCancel(key);

        public bool IsWaiting(TKey key) => inner.IsWaiting(key);

        public void CancelAll() => inner.CancelAll();
    }
}
