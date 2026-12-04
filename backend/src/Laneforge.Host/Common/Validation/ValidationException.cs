namespace Laneforge.Host.Common.Validation;

internal sealed class ValidationException(IReadOnlyList<ValidationFailure> errors) : Exception("Validation failed.")
{
    public IReadOnlyList<ValidationFailure> Errors { get; } = errors;
}
