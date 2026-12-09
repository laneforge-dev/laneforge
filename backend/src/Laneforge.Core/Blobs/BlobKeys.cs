using System.Security.Cryptography;

namespace Laneforge.Core.Blobs;

internal static class BlobKeys
{
    public const int Length = 64;

    public static string Compute(ReadOnlySpan<byte> content) => Convert.ToHexStringLower(SHA256.HashData(content));

    public static string FromHash(ReadOnlySpan<byte> hash) => Convert.ToHexStringLower(hash);

    public static bool IsValid(string? key) => key is { Length: Length } && key.All(char.IsAsciiHexDigitLower);

    public static bool IsValidPrefix(string prefix) => prefix.Length <= Length && prefix.All(char.IsAsciiHexDigitLower);

    public static void EnsureValid(string key)
    {
        if (!IsValid(key))
        {
            throw new ArgumentException("A blob key must be a lowercase hex SHA-256.", nameof(key));
        }
    }
}
