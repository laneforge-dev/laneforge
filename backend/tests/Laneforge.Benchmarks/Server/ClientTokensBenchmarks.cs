using BenchmarkDotNet.Attributes;
using Laneforge.Server.Security;
using Microsoft.Extensions.Configuration;

namespace Laneforge.Benchmarks.Server;

[Scenario("Client tokens", "ClientTokens.Match", 93, "69/93-f5-app-server-foundation", "one 64-character bearer token per operation, compared in constant time")]
public class ClientTokensBenchmarks : BenchmarkBase
{
    private const string UiToken = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";
    private const string Wrong = "fedcba9876543210fedcba9876543210fedcba9876543210fedcba9876543210";

    private ClientTokens _tokens = null!;

    [GlobalSetup]
    public void Setup()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection([new KeyValuePair<string, string?>(ClientTokens.UiTokenVariable, UiToken)])
            .Build();
        _tokens = new ClientTokens(configuration);
    }

    [Benchmark]
    public bool MatchUi() => _tokens.Match(UiToken) == ClientKind.Ui;

    [Benchmark]
    [NewInIssue(93)]
    public bool MatchCli() => _tokens.Match(_tokens.CliToken) == ClientKind.Cli;

    [Benchmark]
    public bool Mismatch() => _tokens.Match(Wrong) == ClientKind.None;
}
