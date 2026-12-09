namespace Laneforge.Core.Blobs.Models;

internal sealed record BlobInfo(string Key, long SizeBytes, DateTimeOffset LastModified);
