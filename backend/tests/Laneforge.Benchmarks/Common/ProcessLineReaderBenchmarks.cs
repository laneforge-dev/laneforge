using System.Buffers;
using BenchmarkDotNet.Attributes;
using Laneforge.Common.Memory;
using Laneforge.Common.Processes;

namespace Laneforge.Benchmarks.Common;

[Scenario(
    "Process line reader",
    "ProcessLineReader.TryReadLine + IBufferPool.Copy",
    73,
    "69/73-f3-common-building-blocks",
    "20 MiB of process output with mixed line lengths from 100 B to 1 MiB (`lines/mixed-20mb.txt`), read line by line")]
public class ProcessLineReaderBenchmarks : BenchmarkBase
{
    private readonly BufferPool _pool = new();
    private byte[] _data = null!;

    [GlobalSetup]
    public void Setup() => _data = BenchmarkFixtures.Bytes("lines/mixed-20mb.txt");

    [Benchmark]
    public long ReadLines()
    {
        var sequence = new ReadOnlySequence<byte>(_data);
        long bytes = 0;
        while (ProcessLineReader.TryReadLine(ref sequence, 2 * 1024 * 1024, out var line))
        {
            using var copy = _pool.Copy(line);
            bytes += copy.Length;
        }

        return bytes;
    }
}
