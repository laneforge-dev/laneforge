namespace Laneforge.Common.Executables;

internal interface IExecutableSearch
{
    ExecutableLookup FindProcessPath(ExecutableQuery query);
    ExecutableLookup FindKnown(ExecutableQuery query);
    Task<ExecutableLookup> FindFreshPathAsync(ExecutableQuery query, TimeSpan timeout, CancellationToken cancellationToken);
}
