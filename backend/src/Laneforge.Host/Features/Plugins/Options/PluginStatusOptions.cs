namespace Laneforge.Host.Features.Plugins.Options;

[Option]
internal sealed class PluginStatusOptions
{
    public bool CheckOnStart { get; set; } = true;

    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(15);

    public TimeSpan InstallTimeout { get; set; } = TimeSpan.FromMinutes(2);

    public string PluginDirectory { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        ".laneforge",
        "plugins");
}
