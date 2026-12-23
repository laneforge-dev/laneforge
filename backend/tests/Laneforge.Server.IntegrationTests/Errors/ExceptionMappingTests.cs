using System.Net;
using System.Text.Json;
using Laneforge.Server.Errors;
using Laneforge.Server.IntegrationTests.Support;
using Laneforge.Testing.Assertions;
using Laneforge.Testing.Hosting;
using Microsoft.AspNetCore.Http;

namespace Laneforge.Server.IntegrationTests.Errors;

public sealed class ExceptionMappingTests : IAsyncLifetime
{
    private readonly ServerHarness _server = new(AppHarness.Create(), TestEndpoints.Map);

    public ValueTask InitializeAsync() => _server.InitializeAsync();

    public ValueTask DisposeAsync() => _server.DisposeAsync();

    [Theory]
    [InlineData(LaneforgeErrorKind.Invalid, HttpStatusCode.BadRequest)]
    [InlineData(LaneforgeErrorKind.NotFound, HttpStatusCode.NotFound)]
    [InlineData(LaneforgeErrorKind.Conflict, HttpStatusCode.Conflict)]
    [InlineData(LaneforgeErrorKind.Unavailable, HttpStatusCode.ServiceUnavailable)]
    [InlineData(LaneforgeErrorKind.Failed, HttpStatusCode.BadGateway)]
    public async Task Each_kind_maps_to_its_status_and_error_code(LaneforgeErrorKind kind, HttpStatusCode status)
    {
        using var response = await _server.Ui.GetAsync($"/api/test/throw/{kind}", TestContext.Current.CancellationToken);

        response.Should().BeProblem(status, $"Test.{kind}");
        response.Should().BeProblem(kind, $"Test.{kind}");
    }

    [Fact]
    public async Task Validation_failure_returns_field_errors()
    {
        using var response = await _server.Ui.GetAsync(TestEndpoints.Invalid, TestContext.Current.CancellationToken);

        response.Should().BeProblem(HttpStatusCode.BadRequest, ErrorCodes.ValidationFailed);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        document.RootElement.GetProperty("errors").GetProperty("name")[0].GetString().Should().Be("Name is required.");
        var field = document.RootElement.GetProperty("fieldErrors")[0];
        field.GetProperty("field").GetString().Should().Be("name");
        field.GetProperty("code").GetString().Should().Be("Test.Text");
        field.GetProperty("text").GetString().Should().Be("Name is required.");
        field.GetProperty("values").ValueKind.Should().Be(JsonValueKind.Object);
        document.RootElement.GetProperty("method").GetString().Should().Be("GET");
        document.RootElement.TryGetProperty("traceId", out _).Should().BeTrue();
    }

    [Fact]
    public async Task Unknown_exception_returns_500_without_details()
    {
        using var response = await _server.Ui.GetAsync(TestEndpoints.Crash, TestContext.Current.CancellationToken);

        response.Should().BeProblem(HttpStatusCode.InternalServerError, ErrorCodes.UnexpectedError);
        (await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).Should().NotContain("secret detail");
    }

    [Fact]
    public void No_kind_maps_to_424()
    {
        Enum.GetValues<LaneforgeErrorKind>().Select(ErrorKindStatus.Of).Should().NotContain(StatusCodes.Status424FailedDependency);
    }
}
