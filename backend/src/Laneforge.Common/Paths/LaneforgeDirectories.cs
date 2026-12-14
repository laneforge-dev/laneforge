using Laneforge.Common.Abstraction.Paths;

namespace Laneforge.Common.Paths;

internal abstract class LaneforgeDirectories : ILaneforgeDirectories
{
    protected LaneforgeDirectories(string userHome)
    {
        UserHome = userHome;
        Root = Environment.GetEnvironmentVariable(LaneforgeEnvironment.DataDirectory) is { Length: > 0 } configured
            ? Path.GetFullPath(configured)
            : Path.Combine(userHome, ".laneforge");
        Database = Path.Combine(Root, "laneforge.db");
        Settings = Path.Combine(Root, "settings");
        Attachments = Path.Combine(Root, "attachments");
        Blobs = Path.Combine(Root, "blobs");
        Worktrees = Path.Combine(Root, "worktrees");
        Plugins = Path.Combine(Root, "plugins");
        DiscoveryFile = Environment.GetEnvironmentVariable(LaneforgeEnvironment.DiscoveryFile) is { Length: > 0 } discovery
            ? Path.GetFullPath(discovery)
            : Path.Combine(Root, "hook.json");
    }

    public string Root { get; }
    public string Database { get; }
    public string Settings { get; }
    public string Attachments { get; }
    public string Blobs { get; }
    public string Worktrees { get; }
    public string Plugins { get; }
    public string DiscoveryFile { get; }
    public string UserHome { get; }

    public void EnsureCreated()
    {
        Directory.CreateDirectory(Root);
        Directory.CreateDirectory(Settings);
        Directory.CreateDirectory(Attachments);
        Directory.CreateDirectory(Blobs);
        Directory.CreateDirectory(Worktrees);
        Directory.CreateDirectory(Plugins);
    }
}
