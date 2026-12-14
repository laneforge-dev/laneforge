namespace Laneforge.App.Persistence.Connections;

internal sealed class StoreOptions
{
    public const string Section = "Laneforge:App:Store";

    public static readonly TimeSpan MinBusyTimeout = TimeSpan.FromSeconds(1);
    public static readonly TimeSpan MaxBusyTimeout = TimeSpan.FromMinutes(5);

    public int MaxIdleConnections { get; set; } = 4;

    public TimeSpan BusyTimeout { get; set; } = TimeSpan.FromSeconds(30);
}
