using AwesomeAssertions.Execution;

namespace Laneforge.Testing.Assertions;

public static class ProblemAssertionExtensions
{
    public static ProblemAssertions Should(this HttpResponseMessage response) =>
        new(response, AssertionChain.GetOrCreate());
}
