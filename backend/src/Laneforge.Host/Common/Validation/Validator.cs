namespace Laneforge.Host.Common.Validation;

internal abstract class Validator<T> : IValidator<T>
{
    public abstract void Validate(T instance, ValidationErrors errors);

    public ValueTask ValidateAsync(T instance, ValidationErrors errors, CancellationToken cancellationToken)
    {
        Validate(instance, errors);
        return ValueTask.CompletedTask;
    }
}
