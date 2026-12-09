namespace Laneforge.Core.Abstraction.Media;

internal interface IFileLauncher
{
    Task OpenAsync(string path, CancellationToken cancellationToken);

    Task RevealAsync(string path, CancellationToken cancellationToken);
}
