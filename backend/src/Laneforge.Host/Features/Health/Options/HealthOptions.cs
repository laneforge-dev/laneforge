using System.Reflection;
using System.ComponentModel.DataAnnotations;

namespace Laneforge.Host.Features.Health.Options;

internal sealed class HealthOptions
{
    public const string Section = nameof(HealthOptions);

    [Required]
    public string Version { get; set; } =
        typeof(HealthOptions).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
        ?? "0.0.0";
}
