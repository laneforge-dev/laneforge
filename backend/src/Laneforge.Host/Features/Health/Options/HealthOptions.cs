using System.Reflection;

namespace Laneforge.Host.Features.Health.Options;

[Option]
internal sealed class HealthOptions
{
    public string Version { get; set; } =
        typeof(HealthOptions).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
        ?? "0.0.0";
}
