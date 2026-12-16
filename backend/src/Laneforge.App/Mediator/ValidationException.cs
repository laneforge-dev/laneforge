using Laneforge.App.Abstraction;

namespace Laneforge.App.Mediator;

internal sealed class ValidationException(IReadOnlyList<ValidationFailure> failures)
    : LaneforgeException(LaneforgeErrorKind.Invalid, "Validation failed", ErrorCodes.ValidationFailed, "One or more fields are invalid.", null), IFieldErrors
{
    public IReadOnlyList<ValidationFailure> Failures { get; } = failures;

    public IReadOnlyDictionary<string, string[]> FieldErrors { get; } = ValidationRules.Group(failures);

    public FieldErrorContract[] Fields { get; } = ValidationRules.Fields(failures);
}
