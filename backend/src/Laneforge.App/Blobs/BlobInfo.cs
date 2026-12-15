namespace Laneforge.App.Blobs;

internal sealed record BlobInfo(string Key, long SizeBytes, DateTimeOffset LastModified);
