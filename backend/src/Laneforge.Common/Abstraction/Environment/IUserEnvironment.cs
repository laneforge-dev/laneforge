namespace Laneforge.Common.Abstraction.Environment;

public interface IUserEnvironment
{
    string Home { get; }

    string ApplicationData { get; }

    string LocalApplicationData { get; }

    string? Variable(string name);

    IReadOnlyDictionary<string, string?> Variables();

    string FreshPath();
}
