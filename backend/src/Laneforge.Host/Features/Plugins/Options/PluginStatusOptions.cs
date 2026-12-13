using System.ComponentModel.DataAnnotations;

#pragma warning disable IL2026

namespace Laneforge.Host.Features.Plugins.Options;

internal sealed class PluginStatusOptions
{
    public const string Section = nameof(PluginStatusOptions);

    public bool CheckOnStart { get; set; } = true;

    [Range(typeof(TimeSpan), "00:00:01", "00:10:00")]
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(15);

    [Range(typeof(TimeSpan), "00:00:01", "01:00:00")]
    public TimeSpan InstallTimeout { get; set; } = TimeSpan.FromMinutes(2);

    [Required]
    public string PluginDirectory { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        ".laneforge",
        "plugins");
}

#pragma warning restore IL2026
