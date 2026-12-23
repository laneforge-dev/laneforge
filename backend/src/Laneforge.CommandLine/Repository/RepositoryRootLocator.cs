using Laneforge.CommandLine.Abstraction.Repository;
using Laneforge.CommandLine.Exceptions;

namespace Laneforge.CommandLine.Repository;

[SingletonService(typeof(IRepositoryRootLocator))]
internal sealed class RepositoryRootLocator : IRepositoryRootLocator
{
    public string Find() => FindAbove(Environment.CurrentDirectory);

    internal static string FindAbove(string start)
    {
        for (var directory = new DirectoryInfo(start); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "backend", "Laneforge.slnx")))
            {
                return directory.FullName;
            }
        }

        throw new RepositoryRootNotFoundException(start);
    }
}
