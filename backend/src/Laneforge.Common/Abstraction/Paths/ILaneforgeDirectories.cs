namespace Laneforge.Common.Abstraction.Paths;

public interface ILaneforgeDirectories
{
    string Root { get; }
    string Database { get; }
    string Settings { get; }
    string Attachments { get; }
    string Blobs { get; }
    string Worktrees { get; }
    string Plugins { get; }
    string Processes { get; }
    string DiscoveryFile { get; }
    string UserHome { get; }
    void EnsureCreated();
}
