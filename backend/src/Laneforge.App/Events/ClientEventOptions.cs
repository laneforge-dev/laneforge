using System.ComponentModel.DataAnnotations;

namespace Laneforge.App.Events;

internal sealed class ClientEventOptions
{
    public const string Section = "Laneforge:App:Events";

    [Range(64, 65536)]
    public int ReplayCapacity { get; set; } = 2048;

    [Range(64, 65536)]
    public int SubscriberCapacity { get; set; } = 2048;
}
