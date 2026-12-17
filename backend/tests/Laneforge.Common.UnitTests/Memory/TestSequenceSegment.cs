using System.Buffers;

namespace Laneforge.Common.UnitTests.Memory;

internal sealed class TestSequenceSegment : ReadOnlySequenceSegment<byte>
{
    public TestSequenceSegment(ReadOnlyMemory<byte> memory) => Memory = memory;

    public TestSequenceSegment Append(ReadOnlyMemory<byte> memory)
    {
        var segment = new TestSequenceSegment(memory) { RunningIndex = RunningIndex + Memory.Length };
        Next = segment;
        return segment;
    }
}
