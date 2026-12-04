namespace Laneforge.Host.Common.Validation;

internal sealed class ValidationErrors
{
    private readonly List<ValidationFailure> failures = [];

    public bool HasErrors => failures.Count > 0;

    public IReadOnlyList<ValidationFailure> Failures => failures;

    public void Add(string propertyName, string errorMessage) =>
        failures.Add(new ValidationFailure(propertyName, errorMessage));

    public bool Require(bool valid, string propertyName, string errorMessage)
    {
        if (!valid)
        {
            Add(propertyName, errorMessage);
        }

        return valid;
    }
}
