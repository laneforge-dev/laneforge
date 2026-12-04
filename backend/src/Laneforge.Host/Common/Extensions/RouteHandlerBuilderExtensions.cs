namespace Laneforge.Host.Common.Extensions;

internal static class RouteHandlerBuilderExtensions
{
    private static readonly int[] DefaultProblemCodes =
    [
        StatusCodes.Status500InternalServerError,
        StatusCodes.Status401Unauthorized,
        StatusCodes.Status400BadRequest
    ];

    extension(RouteHandlerBuilder builder)
    {
        public RouteHandlerBuilder ProducesStandardErrors() => AddStandardErrors(builder, []);

        public RouteHandlerBuilder ProducesStandardErrors(int statusCode) => AddStandardErrors(builder, [statusCode]);

        public RouteHandlerBuilder ProducesStandardErrors(int firstStatusCode, int secondStatusCode) =>
            AddStandardErrors(builder, [firstStatusCode, secondStatusCode]);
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
