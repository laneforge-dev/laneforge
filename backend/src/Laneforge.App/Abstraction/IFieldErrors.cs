namespace Laneforge.App.Abstraction;

public interface IFieldErrors
{
    IReadOnlyDictionary<string, string[]> FieldErrors { get; }

    FieldErrorContract[] Fields { get; }
}
