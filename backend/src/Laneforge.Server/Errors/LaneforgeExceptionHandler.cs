using Laneforge.App.Abstraction;
using Laneforge.Common.Abstraction.Errors;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Laneforge.Server.Errors;

internal sealed class LaneforgeExceptionHandler(IProblemDetailsService problems) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is OperationCanceledException && httpContext.RequestAborted.IsCancellationRequested)
        {
            return true;
        }

        var problem = exception switch
        {
            ILaneforgeException known => new ProblemDetails
            {
                Status = ErrorKindStatus.Of(known.Kind),
                Title = known.Title,
                Detail = exception.Message
            },
            BadHttpRequestException badRequest => new ProblemDetails
            {
                Status = badRequest.StatusCode,
                Title = "Invalid request",
                Detail = badRequest.Message
            },
            _ => new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "Internal Server Error",
                Detail = "An unexpected error has occurred."
            }
        };
        problem.Extensions[ProblemResponses.ErrorCodeKey] = exception switch
        {
            ILaneforgeException known => known.ErrorCode,
            BadHttpRequestException => ErrorCodes.InvalidRequest,
            _ => ErrorCodes.UnexpectedError
        };
        if (exception is ILaneforgeException { Values.Count: > 0 } withValues)
        {
            problem.Extensions[ProblemResponses.ValuesKey] = new Dictionary<string, string>(withValues.Values);
        }

        if (exception is IFieldErrors fields)
        {
            problem.Extensions["errors"] = fields.FieldErrors;
            problem.Extensions[ProblemResponses.FieldErrorsKey] = fields.Fields;
        }

        httpContext.Response.StatusCode = problem.Status!.Value;
        return await problems.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
            Exception = exception
        });
    }
}
