using AwesomeAssertions;
using Laneforge.Testing.Fakes;

namespace Laneforge.Testing.Assertions;

public static class BufferAssertions
{
    public static void HaveNoOutstandingRentals(this CountingBufferPool pool) =>
        pool.Outstanding.Should().Be(0);
}
