using Laneforge.Git.Transactions;

namespace Laneforge.Git.IntegrationTests.Transactions;

internal static class GitStagingSeam
{
    public static bool SimulateCrossVolume
    {
        get => GitStaging.SimulateCrossVolume;
        set => GitStaging.SimulateCrossVolume = value;
    }
}
