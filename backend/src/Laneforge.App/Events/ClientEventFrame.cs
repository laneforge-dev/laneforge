namespace Laneforge.App.Events;

public readonly record struct ClientEventFrame(string? Id, string Type, ReadOnlyMemory<byte> Data);
