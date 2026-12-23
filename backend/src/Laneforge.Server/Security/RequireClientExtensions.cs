namespace Laneforge.Server.Security;

internal static class RequireClientExtensions
{
    public static TBuilder RequireClient<TBuilder>(this TBuilder builder, ClientKind allowed)
        where TBuilder : IEndpointConventionBuilder =>
        builder.WithMetadata(new RequireClientMetadata(allowed));
}
