using System.Security.Cryptography;

namespace Laneforge.Agents.Common.Hooks;

internal static class HookPayloadHash
{
    public static string Of(ReadOnlySpan<byte> bytes)
    {
        Span<byte> hash = stackalloc byte[32];
        SHA256.HashData(bytes, hash);
        return Convert.ToHexString(hash);
    }
}
