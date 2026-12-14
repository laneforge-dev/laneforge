using System.Buffers;
using System.Text;
using BenchmarkDotNet.Attributes;
using Laneforge.Common.Memory;
using Laneforge.Common.Processes;

namespace Laneforge.Benchmarks.Common;

public class ProcessLineReaderBenchmarks : BenchmarkBase
{
    private const int DataSize = 20 * 1024 * 1024;
    private readonly BufferPool _pool = new();
    private byte[] _data = null!;

    [GlobalSetup]
    public void Setup() => _data = CreateData();

    [Benchmark(Baseline = true)]
    public long PipeLineReader()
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

    [Benchmark]
    public async Task<long> StreamReaderAsync()
    {
        await using var stream = new MemoryStream(_data, writable: false);
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: false);
        long characters = 0;
        while (await reader.ReadLineAsync() is { } line)
        {
            characters += line.Length;
        }

        return characters;
    }

    private static byte[] CreateData()
    {
        int[] lengths = [100, 4 * 1024, 64 * 1024, 1024 * 1024];
        using var stream = new MemoryStream(DataSize + 1024 * 1024);
        var value = (byte)'x';
        var index = 0;
        while (stream.Length < DataSize)
        {
            var length = Math.Min(lengths[index++ % lengths.Length], checked((int)(DataSize - stream.Length - 1)));
            if (length <= 0)
            {
                break;
            }

            var line = new byte[length];
            line.AsSpan().Fill(value);
            stream.Write(line);
            stream.WriteByte((byte)'\n');
        }

        return stream.ToArray();
    }
}
