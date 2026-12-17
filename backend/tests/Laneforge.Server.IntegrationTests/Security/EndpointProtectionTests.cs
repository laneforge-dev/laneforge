using Laneforge.Server.IntegrationTests.Support;
using Laneforge.Testing.Hosting;

namespace Laneforge.Server.IntegrationTests.Security;

public sealed class EndpointProtectionTests
{
    [Fact]
    public async Task Endpoint_without_require_client_fails_startup()
    {
        await using var server = new ServerHarness(AppHarness.Create(), UnprotectedEndpoint.Map);

        var act = async () => await server.InitializeAsync();

        (await act.Should().ThrowAsync<InvalidOperationException>()).Which.Message.Should().Contain("/api/test/open");
    }
}
