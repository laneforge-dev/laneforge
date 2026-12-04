using System.Security.Cryptography;
using System.Text;

namespace Laneforge.Host.Common.Infrastructure.Security;

[SingletonService]
internal sealed class SidecarToken(IConfiguration configuration)
{
    public const string ConfigurationKey = "LANEFORGE_TOKEN";

    private readonly byte[] _expected = Encoding.UTF8.GetBytes(Read(configuration));

    public bool Matches(ReadOnlySpan<char> candidate)
    {
        var candidateBytes = Encoding.UTF8.GetBytes(candidate.ToArray());
        return CryptographicOperations.FixedTimeEquals(candidateBytes, _expected);
    }

    public static string Read(IConfiguration configuration) =>
        configuration[ConfigurationKey] is { Length: > 0 } token
            ? token
            : throw new InvalidOperationException($"The environment variable '{ConfigurationKey}' must be set.");
}
