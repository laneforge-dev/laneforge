using System.Buffers;
using System.Security.Cryptography;

namespace Laneforge.App.Blobs;

internal static class BlobKeys
{
    public const int Length = 64;

    private const int HashBytes = 32;

    private static readonly SearchValues<char> LowerHex = SearchValues.Create("0123456789abcdef");

    public static string Compute(ReadOnlySpan<byte> content)
    {
        Span<byte> hash = stackalloc byte[HashBytes];
        SHA256.HashData(content, hash);
        return Convert.ToHexStringLower(hash);
    }

    public static string FromHash(IncrementalHash hash)
    {
        Span<byte> bytes = stackalloc byte[HashBytes];
        hash.GetHashAndReset(bytes);
        return Convert.ToHexStringLower(bytes);
    }

    public static bool IsValid(string? key) => key is { Length: Length } && !key.AsSpan().ContainsAnyExcept(LowerHex);

    public static bool IsValidPrefix(string prefix) => prefix.Length <= Length && !prefix.AsSpan().ContainsAnyExcept(LowerHex);

    public static void EnsureValid(string key)
    {
        if (!IsValid(key))
        {
            throw new ArgumentException("A blob key must be a lowercase hex SHA-256.", nameof(key));
        }
    }
}
