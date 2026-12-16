using System.Reflection;
using Laneforge.Contracts.Common;
using Laneforge.Testing.Hosting;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Server.IntegrationTests.Composition;

public sealed class EndpointTableTests : IAsyncLifetime
{
    private readonly ServerHarness _server = new(AppHarness.Create());

    public ValueTask InitializeAsync() => _server.InitializeAsync();

    public ValueTask DisposeAsync() => _server.DisposeAsync();

    [Fact]
    public void Every_route_constant_except_the_lane_location_is_mapped_and_no_endpoint_is_mapped_twice()
    {
        var endpoints = _server.Application.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .SelectMany(endpoint => (endpoint.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods ?? ["*"])
                .Select(method => (Method: method, Route: WithoutConstraints(endpoint.RoutePattern.RawText!))))
            .ToArray();

        endpoints.Should().OnlyHaveUniqueItems();
        var mapped = endpoints.Select(endpoint => endpoint.Route).ToHashSet();
        Routes().Except(mapped).Should().Equal(ApiRoutes.Repositories.LaneById);
        mapped.Except(Routes()).Should().BeEmpty();
    }

    private static string[] Routes() =>
    [
        .. typeof(ApiRoutes).GetNestedTypes()
            .SelectMany(type => type.GetFields(BindingFlags.Public | BindingFlags.Static))
            .Where(field => field.IsLiteral)
            .Select(field => (string)field.GetRawConstantValue()!)
            .Distinct()
    ];

    private static string WithoutConstraints(string route) =>
        System.Text.RegularExpressions.Regex.Replace(route, @"\{(\w+):[^}]+\}", "{$1}");
}
