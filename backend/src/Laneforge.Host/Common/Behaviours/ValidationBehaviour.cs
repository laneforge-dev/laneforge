namespace Laneforge.Host.Common.Behaviours;

internal sealed class ValidationBehaviour<TMessage, TResponse>(IEnumerable<IValidator<TMessage>> validators)
    : IPipelineBehavior<TMessage, TResponse>
    where TMessage : IMessage
{
    public async ValueTask<TResponse> Handle(
        TMessage message,
        MessageHandlerDelegate<TMessage, TResponse> next,
        CancellationToken cancellationToken)
    {
        IValidator<TMessage>[] messageValidators = [.. validators];
        if (messageValidators.Length == 0)
        {
            return await next(message, cancellationToken);
        }

        var results = new ValidationErrors[messageValidators.Length];
        for (var i = 0; i < results.Length; i++)
        {
            results[i] = new ValidationErrors();
        }

        if (messageValidators.Length == 1)
        {
            await messageValidators[0].ValidateAsync(message, results[0], cancellationToken);
        }
        else
        {
            await Task.WhenAll(messageValidators.Select((validator, index) =>
                validator.ValidateAsync(message, results[index], cancellationToken).AsTask()));
        }

        List<ValidationFailure> failures = [.. results.SelectMany(result => result.Failures)];
        if (failures.Count > 0)
        {
            throw new ValidationException(failures);
        }

        return await next(message, cancellationToken);
    }
}
