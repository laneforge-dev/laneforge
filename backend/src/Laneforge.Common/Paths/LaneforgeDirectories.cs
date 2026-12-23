using Laneforge.Common.Abstraction.Environment;
using Laneforge.Common.Abstraction.Paths;

namespace Laneforge.Common.Paths;

[SingletonService(typeof(ILaneforgeDirectories))]
internal sealed class LaneforgeDirectories : ILaneforgeDirectories
{
    public LaneforgeDirectories(IUserEnvironment environment)
    {
        UserHome = environment.Home;
        Root = environment.Variable(LaneforgeEnvironment.DataDirectory) is { Length: > 0 } configured
            ? Path.GetFullPath(configured)
            : Path.Combine(UserHome, ".laneforge");
        Database = Path.Combine(Root, "laneforge.db");
        Settings = Path.Combine(Root, "settings");
        Attachments = Path.Combine(Root, "attachments");
        Blobs = Path.Combine(Root, "blobs");
        Worktrees = Path.Combine(Root, "worktrees");
        Plugins = Path.Combine(Root, "plugins");
        Processes = Path.Combine(Root, "processes");
        DiscoveryFile = environment.Variable(LaneforgeEnvironment.DiscoveryFile) is { Length: > 0 } discovery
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
    public string Processes { get; }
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
        Directory.CreateDirectory(Processes);
    }
}
