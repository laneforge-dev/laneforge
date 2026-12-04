using System.Text.Json.Serialization;

namespace Laneforge.Contracts.Features.LiveSessions.Models;

public sealed record DiscoveryFileContract(
    [property: JsonPropertyName("port")] int Port,
    [property: JsonPropertyName("token")] string Token);
