namespace Laneforge.Testing.Hosting;

public sealed record SseMessage(string? Id, string Event, string Data);
