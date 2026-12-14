namespace Laneforge.Common.Executables;

internal sealed class ExecutableOptions
{
    public const string Section = "Laneforge:Common:Executables";
    public TimeSpan HitLifetime { get; set; } = TimeSpan.FromMinutes(10);
    public TimeSpan MissLifetime { get; set; } = TimeSpan.FromSeconds(30);
    public TimeSpan LoginShellTimeout { get; set; } = TimeSpan.FromSeconds(5);
}
