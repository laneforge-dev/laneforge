using System.Collections.Concurrent;
using Laneforge.App.Abstraction.Validation;

namespace Laneforge.App.Mediator;

[SingletonService]
internal sealed class ValidatorRegistry(IServiceProvider services)
{
    private readonly ConcurrentDictionary<Type, object> _validators = new();

    public IValidator<TMessage>[] For<TMessage>() =>
        (IValidator<TMessage>[])_validators.GetOrAdd(
            typeof(TMessage),
            static (_, provider) => provider.GetServices<IValidator<TMessage>>().ToArray(),
            services);
}
