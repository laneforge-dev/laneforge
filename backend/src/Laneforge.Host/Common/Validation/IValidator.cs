namespace Laneforge.Host.Common.Validation;

internal interface IValidator<in T>
{
    ValueTask ValidateAsync(T instance, ValidationErrors errors, CancellationToken cancellationToken);
}
