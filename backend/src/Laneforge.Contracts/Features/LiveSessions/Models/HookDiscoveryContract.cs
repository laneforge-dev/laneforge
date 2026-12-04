using System.Text.Json.Serialization;

namespace Laneforge.Contracts.Features.LiveSessions.Models;

public sealed record HookDiscoveryContract(
    [property: JsonPropertyName("port")] int Port,
    [property: JsonPropertyName("token")] string Token);
