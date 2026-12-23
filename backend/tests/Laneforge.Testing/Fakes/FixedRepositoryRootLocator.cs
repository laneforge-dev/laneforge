using Laneforge.CommandLine.Abstraction.Repository;

namespace Laneforge.Testing.Fakes;

public sealed class FixedRepositoryRootLocator(string root) : IRepositoryRootLocator
{
    public string Find() => root;
}
