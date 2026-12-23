using Mediator;

namespace Laneforge.App.Mediator;

internal sealed class ValidationBehaviour<TMessage, TResponse>(ValidatorRegistry registry) : IPipelineBehavior<TMessage, TResponse>
    where TMessage : IMessage
{
    public ValueTask<TResponse> Handle(
        TMessage message,
        MessageHandlerDelegate<TMessage, TResponse> next,
        CancellationToken cancellationToken)
    {
        var validators = registry.For<TMessage>();
        if (validators.Length != 0)
        {
            var errors = new ValidationErrors();
            for (var i = 0; i < validators.Length; i++)
            {
                validators[i].Validate(message, ref errors);
            }

            if (errors.HasErrors)
            {
                throw new ValidationException(errors.Failures);
            }
        }

        return next(message, cancellationToken);
    }
}
