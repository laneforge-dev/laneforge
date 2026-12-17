using AwesomeAssertions.Execution;
using Laneforge.Testing.Hosting;

namespace Laneforge.Testing.Assertions;

public static class SseAssertionExtensions
{
    public static SseAssertions Should(this SseReader reader) =>
        new(reader, AssertionChain.GetOrCreate());
}
