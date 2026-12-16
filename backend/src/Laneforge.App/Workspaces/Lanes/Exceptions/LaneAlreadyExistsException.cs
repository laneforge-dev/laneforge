namespace Laneforge.App.Workspaces.Lanes.Exceptions;

public sealed class LaneAlreadyExistsException(string name)
    : LaneforgeException(LaneforgeErrorKind.Conflict, "Lane already exists", ErrorCodes.LaneAlreadyExists, $"A lane named '{name}' already exists.")
{
    public string Name { get; } = name;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "name", name } };
}
