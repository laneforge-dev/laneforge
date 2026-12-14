using System.Security.Cryptography;
using System.Text;
using BenchmarkDotNet.Attributes;
using Laneforge.Server.Security;
using Microsoft.Extensions.Configuration;

namespace Laneforge.Benchmarks.Server;

public class ClientTokensBenchmarks : BenchmarkBase
{
    private const string UiToken = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";
    private const string Wrong = "fedcba9876543210fedcba9876543210fedcba9876543210fedcba9876543210";

    private ClientTokens _tokens = null!;
    private byte[] _legacyExpected = null!;

    [GlobalSetup]
    public void Setup()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection([new KeyValuePair<string, string?>(ClientTokens.UiTokenVariable, UiToken)])
            .Build();
        _tokens = new ClientTokens(configuration);
        _legacyExpected = Encoding.UTF8.GetBytes(UiToken);
    }

    [Benchmark(Baseline = true)]
    public bool LegacyMatchUi() =>
        CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(UiToken.AsSpan().ToArray()), _legacyExpected);

    [Benchmark]
    public bool MatchUi() => _tokens.Match(UiToken) == ClientKind.Ui;

    [Benchmark]
    public bool MatchCli() => _tokens.Match(_tokens.CliToken) == ClientKind.Cli;

    [Benchmark]
    public bool Mismatch() => _tokens.Match(Wrong) == ClientKind.None;
}
