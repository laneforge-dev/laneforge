namespace Laneforge.Server.Endpoints;

internal static class ProducesExtensions
{
    private static readonly int[] DefaultProblemCodes =
    [
        StatusCodes.Status500InternalServerError,
        StatusCodes.Status401Unauthorized,
        StatusCodes.Status400BadRequest
    ];

    extension(RouteHandlerBuilder builder)
    {
        public RouteHandlerBuilder ProducesStandardErrors(params int[] statusCodes) => AddStandardErrors(builder, statusCodes);
    }

    private static RouteHandlerBuilder AddStandardErrors(RouteHandlerBuilder builder, int[] additionalStatusCodes)
    {
        foreach (var code in DefaultProblemCodes.Concat(additionalStatusCodes).Distinct())
        {
            builder.ProducesProblem(code);
        }

        return builder;
    }
}
