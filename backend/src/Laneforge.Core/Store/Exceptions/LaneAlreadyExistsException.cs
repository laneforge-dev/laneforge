using Laneforge.Core.Abstraction.Common;

namespace Laneforge.Core.Store.Exceptions;

internal sealed class LaneAlreadyExistsException(Guid repositoryId, string name)
    : Exception($"A lane named '{name}' already exists in repository '{repositoryId}'."), ILaneforgeException
{
    public Guid RepositoryId { get; } = repositoryId;

    public string Name { get; } = name;
}
