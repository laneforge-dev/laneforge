using Microsoft.AspNetCore.Mvc;

namespace Laneforge.Server.Errors;

[SingletonService]
internal sealed class ProblemResponses(IProblemDetailsService problems)
{
    public const string ErrorCodeKey = "errorCode";
    public const string ValuesKey = "values";
    public const string FieldErrorsKey = "fieldErrors";
    public const string CurrentKey = "current";

    public ValueTask WriteAsync(HttpContext context, int status, string title, string detail, string errorCode, IReadOnlyDictionary<string, string>? values = null)
    {
        context.Response.StatusCode = status;
        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail
        };
        problem.Extensions[ErrorCodeKey] = errorCode;
        if (values is not null)
        {
            problem.Extensions[ValuesKey] = new Dictionary<string, string>(values);
        }

        return problems.WriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = problem
        });
    }
}
