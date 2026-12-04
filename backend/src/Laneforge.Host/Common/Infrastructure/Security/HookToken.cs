using System.Security.Cryptography;
using System.Text;

namespace Laneforge.Host.Common.Infrastructure.Security;

[SingletonService]
internal sealed class HookToken
{
    private readonly byte[] _expected;

    public HookToken()
    {
        Value = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));
        _expected = Encoding.UTF8.GetBytes(Value);
    }

    public string Value { get; }

    public bool Matches(ReadOnlySpan<char> candidate)
    {
        var candidateBytes = Encoding.UTF8.GetBytes(candidate.ToArray());
        return CryptographicOperations.FixedTimeEquals(candidateBytes, _expected);
    }
}
