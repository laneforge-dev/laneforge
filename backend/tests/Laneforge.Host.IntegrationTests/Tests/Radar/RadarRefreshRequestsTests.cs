using Laneforge.Host.Features.Radar.Services;

namespace Laneforge.Host.IntegrationTests.Tests.Radar;

public sealed class RadarRefreshRequestsTests
{
    [Fact]
    public async Task ReadAllAsync_Should_CoalesceDuplicateRepositoryRequests()
    {
        var requests = new RadarRefreshRequests();
        var repositoryId = Guid.NewGuid();
        requests.Request(repositoryId);
        requests.Request(repositoryId);

        await using var enumerator = requests.ReadAllAsync(TestContext.Current.CancellationToken)
            .GetAsyncEnumerator(TestContext.Current.CancellationToken);

        (await enumerator.MoveNextAsync()).Should().BeTrue();
        enumerator.Current.Should().Be(repositoryId);
    }

    [Fact]
    public async Task ReadAllAsync_Should_AllowNewRequestAfterRepositoryWasRead()
    {
        var requests = new RadarRefreshRequests();
        var repositoryId = Guid.NewGuid();
        requests.Request(repositoryId);

        await using var enumerator = requests.ReadAllAsync(TestContext.Current.CancellationToken)
            .GetAsyncEnumerator(TestContext.Current.CancellationToken);
        (await enumerator.MoveNextAsync()).Should().BeTrue();
        requests.Request(repositoryId);

        (await enumerator.MoveNextAsync()).Should().BeTrue();
        enumerator.Current.Should().Be(repositoryId);
    }
}
