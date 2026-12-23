using Laneforge.App.IntegrationTests.Support;
using Laneforge.App.Persistence.Connections;
using Laneforge.Testing.Hosting;

namespace Laneforge.App.IntegrationTests.Persistence.Connections;

public sealed class ConnectionPragmaTests : IAsyncLifetime
{
    private const long MemoryTempStore = 2;
    private const long NormalSynchronous = 1;

    private readonly AppHarness _harness = AppHarness.Create()
        .WithConfiguration($"{StoreOptions.Section}:{nameof(StoreOptions.CacheSizeKibibytes)}", "8192")
        .WithConfiguration($"{StoreOptions.Section}:{nameof(StoreOptions.MmapSizeBytes)}", "134217728")
        .WithConfiguration($"{StoreOptions.Section}:{nameof(StoreOptions.JournalSizeLimitBytes)}", "33554432")
        .Build();

    public ValueTask InitializeAsync() => _harness.InitializeAsync();

    public ValueTask DisposeAsync() => _harness.DisposeAsync();

    [Fact]
    public void A_pooled_connection_reports_the_configured_pragmas()
    {
        var values = _harness.WithConnection((_, connection) => new[]
        {
            connection.ReadInt64("PRAGMA cache_size;"),
            connection.ReadInt64("PRAGMA temp_store;"),
            connection.ReadInt64("PRAGMA mmap_size;"),
            connection.ReadInt64("PRAGMA journal_size_limit;"),
            connection.ReadInt64("PRAGMA synchronous;")
        });

        values.Should().Equal(-8192L, MemoryTempStore, 134_217_728L, 33_554_432L, NormalSynchronous);
    }

    [Fact]
    public void The_defaults_are_valid()
    {
        new StoreOptionsValidator().Validate(null, new StoreOptions()).Succeeded.Should().BeTrue();
    }

    [Theory]
    [InlineData(1023, 0, 1L << 20, 60)]
    [InlineData(262_145, 0, 1L << 20, 60)]
    [InlineData(16_384, -1, 1L << 20, 60)]
    [InlineData(16_384, (1L << 30) + 1, 1L << 20, 60)]
    [InlineData(16_384, 0, (1L << 20) - 1, 60)]
    [InlineData(16_384, 0, (1L << 30) + 1, 60)]
    [InlineData(16_384, 0, 1L << 20, 9)]
    [InlineData(16_384, 0, 1L << 20, 7 * 24 * 60 + 1)]
    public void The_validator_rejects_values_out_of_range(int cacheKibibytes, long mmapBytes, long journalBytes, int optimizeMinutes)
    {
        var options = new StoreOptions
        {
            CacheSizeKibibytes = cacheKibibytes,
            MmapSizeBytes = mmapBytes,
            JournalSizeLimitBytes = journalBytes,
            OptimizeInterval = TimeSpan.FromMinutes(optimizeMinutes)
        };

        new StoreOptionsValidator().Validate(null, options).Failed.Should().BeTrue();
    }
}
