using Laneforge.Common.Abstraction.Paths;

namespace Laneforge.Testing.Fakes;

public sealed class FakeLaneforgeDirectories(string root) : ILaneforgeDirectories
{
    public string Root { get; } = root;
    public string Database => Path.Combine(Root, "laneforge.db");
    public string Settings => Path.Combine(Root, "settings");
    public string Attachments => Path.Combine(Root, "attachments");
    public string Blobs => Path.Combine(Root, "blobs");
    public string Worktrees => Path.Combine(Root, "worktrees");
    public string Plugins => Path.Combine(Root, "plugins");
    public string Processes => Path.Combine(Root, "processes");
    public string DiscoveryFile => Path.Combine(Root, "discovery.json");
    public string UserHome => Root;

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
