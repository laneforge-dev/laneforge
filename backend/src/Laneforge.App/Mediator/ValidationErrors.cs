namespace Laneforge.App.Mediator;

internal struct ValidationErrors
{
    private List<ValidationFailure>? _failures;

    public readonly bool HasErrors => _failures is { Count: > 0 };

    public readonly IReadOnlyList<ValidationFailure> Failures => _failures ?? [];

    public void Add(string propertyName, DisplayText error) =>
        (_failures ??= []).Add(new ValidationFailure(propertyName, error));

    public bool Require(bool valid, string propertyName, DisplayText error)
    {
        if (!valid)
        {
            Add(propertyName, error);
        }

        return valid;
    }
}
