using BenchmarkDotNet.Attributes;
using Laneforge.Host.Common.Infrastructure.Security;
using Microsoft.Extensions.Configuration;

namespace Laneforge.Benchmarks.Baseline.Server;

[Scenario("SidecarToken.Matches")]
public class ClientTokensBenchmarks : BenchmarkBase
{
    private const string UiToken = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";
    private const string Wrong = "fedcba9876543210fedcba9876543210fedcba9876543210fedcba9876543210";

    private SidecarToken _token = null!;

    [GlobalSetup]
    public void Setup()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection([new KeyValuePair<string, string?>(SidecarToken.ConfigurationKey, UiToken)])
            .Build();
        _token = new SidecarToken(configuration);
    }

    [Benchmark]
    public bool MatchUi() => _token.Matches(UiToken);

    [Benchmark]
    public bool Mismatch() => !_token.Matches(Wrong);
}
