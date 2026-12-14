namespace Laneforge.App.Mediator;

internal struct ValidationErrors
{
    private List<ValidationFailure>? _failures;

    public readonly bool HasErrors => _failures is { Count: > 0 };

    public readonly IReadOnlyList<ValidationFailure> Failures => _failures ?? [];

    public void Add(string propertyName, string errorMessage) =>
        (_failures ??= []).Add(new ValidationFailure(propertyName, errorMessage));

    public bool Require(bool valid, string propertyName, string errorMessage)
    {
        if (!valid)
        {
            Add(propertyName, errorMessage);
        }

        return valid;
    }
}
