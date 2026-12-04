namespace Laneforge.Host.Common.Extensions;

internal static class ProblemDetailsServiceExtensions
{
    public const string ErrorCodeKey = "errorCode";

    extension(IProblemDetailsService problemDetailsService)
    {
        public ValueTask WriteProblemAsync(
            HttpContext httpContext,
            int statusCode,
            string title,
            string detail,
            string errorCode)
        {
            httpContext.Response.StatusCode = statusCode;
            var problemDetails = new ProblemDetails
            {
                Status = statusCode,
                Title = title,
                Detail = detail,
                Instance = httpContext.Request.Path
            };
            problemDetails.Extensions[ErrorCodeKey] = errorCode;

            return problemDetailsService.WriteAsync(new ProblemDetailsContext
            {
                HttpContext = httpContext,
                ProblemDetails = problemDetails
            });
        }
    }
}
