using System.Net;
using System.Text.Json;
using AwesomeAssertions.Execution;
using Laneforge.Common.Errors;
using Laneforge.Server.Errors;

namespace Laneforge.Testing.Assertions;

public sealed class ProblemAssertions(HttpResponseMessage subject, AssertionChain chain)
{
    public HttpResponseMessage Subject { get; } = subject;

    public ProblemAssertions HaveStatusCode(HttpStatusCode status, string because = "", params object[] becauseArgs)
    {
        chain.BecauseOf(because, becauseArgs)
            .ForCondition(Subject.StatusCode == status)
            .FailWith("Expected status {0}{reason}, but found {1}.", (int)status, (int)Subject.StatusCode);
        return this;
    }

    public ProblemAssertions BeProblem(LaneforgeErrorKind kind, string errorCode, string because = "", params object[] becauseArgs) =>
        BeProblem((HttpStatusCode)ErrorKindStatus.Of(kind), errorCode, because, becauseArgs);

    public ProblemAssertions BeProblem(HttpStatusCode status, string errorCode, string because = "", params object[] becauseArgs)
    {
        HaveStatusCode(status, because, becauseArgs);
        var mediaType = Subject.Content.Headers.ContentType?.MediaType;
        chain.BecauseOf(because, becauseArgs)
            .ForCondition(mediaType == "application/problem+json")
            .FailWith("Expected a problem+json response{reason}, but found {0}.", mediaType);
        var body = Subject.Content.ReadAsByteArrayAsync().GetAwaiter().GetResult();
        using var document = JsonDocument.Parse(body);
        var actual = document.RootElement.TryGetProperty(ProblemResponses.ErrorCodeKey, out var code) ? code.GetString() : null;
        chain.BecauseOf(because, becauseArgs)
            .ForCondition(actual == errorCode)
            .FailWith("Expected error code {0}{reason}, but found {1}.", errorCode, actual);
        return this;
    }
}
