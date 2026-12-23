using System.Security.Cryptography;
using System.Text;

namespace Laneforge.Server.Security;

[SingletonService]
internal sealed class ClientTokens
{
    public const string UiTokenVariable = "LANEFORGE_TOKEN";
    private const int MaxTokenBytes = 128;

    private readonly byte[] _ui;
    private readonly byte[] _cli;

    public ClientTokens(IConfiguration configuration)
    {
        var ui = configuration[UiTokenVariable] is { Length: > 0 } value
            ? value
            : throw new InvalidOperationException($"The environment variable '{UiTokenVariable}' must be set.");
        _ui = Encoding.UTF8.GetBytes(ui);
        CliToken = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));
        _cli = Encoding.UTF8.GetBytes(CliToken);
    }

    public string CliToken { get; }

    public ClientKind Match(ReadOnlySpan<char> candidate)
    {
        if (Encoding.UTF8.GetMaxByteCount(candidate.Length) > MaxTokenBytes * 4)
        {
            return ClientKind.None;
        }

        Span<byte> buffer = stackalloc byte[MaxTokenBytes * 4];
        var written = Encoding.UTF8.GetBytes(candidate, buffer);
        var bytes = buffer[..written];
        if (CryptographicOperations.FixedTimeEquals(bytes, _ui))
        {
            return ClientKind.Ui;
        }

        return CryptographicOperations.FixedTimeEquals(bytes, _cli) ? ClientKind.Cli : ClientKind.None;
    }
}
