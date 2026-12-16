using Microsoft.AspNetCore.Mvc;

namespace Laneforge.Server.Errors;

[SingletonService]
internal sealed class ProblemResponses(IProblemDetailsService problems)
{
    public const string ErrorCodeKey = "errorCode";
    public const string ValuesKey = "values";

    public ValueTask WriteAsync(HttpContext context, int status, string title, string detail, string errorCode)
    {
        context.Response.StatusCode = status;
        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail
        };
        problem.Extensions[ErrorCodeKey] = errorCode;
        return problems.WriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = problem
        });
    }
}
