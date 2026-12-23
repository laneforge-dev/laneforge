using Laneforge.App.Abstraction;

namespace Laneforge.App.Mediator;

internal sealed class ValidationException(IReadOnlyList<ValidationFailure> failures)
    : LaneforgeException(LaneforgeErrorKind.Invalid, "Validation failed", ErrorCodes.ValidationFailed, "Some fields are invalid. Fix them, then try again.", null), IFieldErrors
{
    public IReadOnlyList<ValidationFailure> Failures { get; } = failures;

    public IReadOnlyDictionary<string, string[]> FieldErrors { get; } = ValidationRules.Group(failures);

    public FieldErrorContract[] Fields { get; } = ValidationRules.Fields(failures);
}
