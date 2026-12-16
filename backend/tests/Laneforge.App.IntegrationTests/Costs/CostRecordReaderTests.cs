using Laneforge.App.Costs.Insights;
using Laneforge.App.IntegrationTests.Support;
using Laneforge.App.Runtime.CacheKeys;
using Laneforge.App.Sessions.Models;
using Laneforge.Contracts.Sessions.Models;
using Laneforge.Testing.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.App.IntegrationTests.Costs;

public sealed class CostRecordReaderTests : IAsyncLifetime
{
    private readonly AppHarness _harness = AppHarness.Create().Build();
    private AgentSessionRecord _session = null!;

    public async ValueTask InitializeAsync()
    {
        await _harness.InitializeAsync();
        var repository = Seed.Repository();
        var lane = Seed.Lane(repository.Id);
        _session = Seed.Session(repository.Id, lane.Id);
        await _harness.CommitAsync(work =>
        {
            work.Store.Repositories.Add(repository);
            work.Store.Lanes.Add(lane);
            work.Store.AgentSessions.Add(_session);
        });
        await AddAsync(2, Seed.Now.AddDays(-2), "model-b", 0.5, CostSourceContract.Estimated);
        await AddAsync(1, Seed.Now, null, null, null);
    }

    public ValueTask DisposeAsync() => _harness.DisposeAsync();

    [Fact]
    public async Task Columns_are_read_in_sequence_order()
    {
        var records = (await ReadAsync(2)).Records;

        records.Select(record => record.EventSequence).Should().Equal(1, 2);
        records[0].Model.Should().BeNull();
        records[0].CostUsd.Should().BeNull();
        records[0].Source.Should().BeNull();
        records[1].Model.Should().Be("model-b");
        records[1].InputTokens.Should().Be(10);
        records[1].OutputTokens.Should().Be(20);
        records[1].ContextTokens.Should().Be(30);
        records[1].CostUsd.Should().Be(0.5);
        records[1].Source.Should().Be(CostSourceContract.Estimated);
        records[1].OccurredAt.Should().Be(Seed.Now.AddDays(-2));
    }

    [Fact]
    public async Task Between_keeps_only_records_in_the_range()
    {
        var records = await ReadAsync(2);

        records.Between(Seed.Now.AddDays(-1), Seed.Now.AddDays(1)).Select(record => record.EventSequence).Should().Equal(1);
    }

    [Fact]
    public async Task Same_last_sequence_hits_the_cache_and_a_new_record_misses()
    {
        var first = await ReadAsync(2);
        await AddAsync(3, Seed.Now, "model-c", 1, CostSourceContract.Reported);

        (await ReadAsync(2)).Should().BeSameAs(first);
        (await ReadAsync(3)).Records.Should().HaveCount(3);
    }

    private async Task<SessionCostRecords> ReadAsync(long lastSequence)
    {
        await using var scope = _harness.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<CostRecordReader>().ReadAsync(new SessionCostRecordsKey(_session.Id, lastSequence), TestContext.Current.CancellationToken);
    }

    private Task AddAsync(long sequence, DateTimeOffset at, string? model, double? cost, CostSourceContract? source) =>
        _harness.CommitAsync(work =>
        {
            var record = Seed.Cost(_session, sequence);
            record.OccurredAt = at;
            record.Model = model;
            record.CostUsd = cost;
            record.Source = source;
            if (model is not null)
            {
                record.InputTokens = 10;
                record.OutputTokens = 20;
                record.ContextTokens = 30;
            }

            work.Store.CostRecords.Add(record);
        });
}
