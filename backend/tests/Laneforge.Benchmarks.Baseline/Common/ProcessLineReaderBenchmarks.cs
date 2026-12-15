using System.Text;
using BenchmarkDotNet.Attributes;

namespace Laneforge.Benchmarks.Baseline.Common;

[Scenario("StreamReader.ReadLineAsync (AgentProcessRun.PumpAsync)")]
public class ProcessLineReaderBenchmarks : BenchmarkBase
{
    private byte[] _data = null!;

    [GlobalSetup]
    public void Setup() => _data = BenchmarkFixtures.Bytes("lines/mixed-20mb.txt");

    [Benchmark]
    public async Task<long> ReadLines()
    {
        using var reader = new StreamReader(new MemoryStream(_data, writable: false), Encoding.UTF8);
        long characters = 0;
        while (await reader.ReadLineAsync() is { } line)
        {
            characters += line.Length;
        }

        return characters;
    }
}
