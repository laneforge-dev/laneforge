using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace Laneforge.Server.Health;

internal sealed class HealthOptions
{
    public const string Section = "Laneforge:Server:Health";

    [Required]
    public string Version { get; set; } =
        typeof(HealthOptions).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
        ?? "0.0.0";
}
