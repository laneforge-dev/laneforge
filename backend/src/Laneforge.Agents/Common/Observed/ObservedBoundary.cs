using System.Security.Cryptography;

namespace Laneforge.Agents.Common.Observed;

internal static class ObservedBoundary
{
    public const int Bytes = 4096;

    public static async Task<string> HashAsync(FileStream stream, long offset, IBufferPool pool, CancellationToken cancellationToken)
    {
        var length = (int)Math.Min(offset, Bytes);
        if (length == 0)
        {
            return string.Empty;
        }

        using var buffer = pool.Rent<byte>(length);
        stream.Seek(offset - length, SeekOrigin.Begin);
        var memory = buffer.GetMemory(length)[..length];
        await stream.ReadExactlyAsync(memory, cancellationToken);
        buffer.Advance(length);
        return Hash(buffer.WrittenSpan);
    }

    public static string Hash(ReadOnlySpan<byte> bytes)
    {
        Span<byte> hash = stackalloc byte[32];
        SHA256.HashData(bytes, hash);
        return Convert.ToHexString(hash);
    }
}
