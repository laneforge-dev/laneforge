using Laneforge.App.IntegrationTests.Sessions.Support;
using Laneforge.App.IntegrationTests.Support;
using Laneforge.App.Persistence;
using Laneforge.App.Sessions.PendingInputs.Models;
using Laneforge.App.Sessions.PendingInputs.Prune;
using Laneforge.Contracts.Sessions.Models;
using Laneforge.Testing.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SQLite.Framework;

namespace Laneforge.App.IntegrationTests.Sessions.PendingInputs.Prune;

public sealed class PruneResolvedPendingInputsTests : IAsyncLifetime
{
    private const int BatchSize = 3;

    private readonly AppHarness _harness = AppHarness.Create()
        .WithConfiguration($"{PendingInputPruneOptions.Section}:{nameof(PendingInputPruneOptions.BatchSize)}", BatchSize.ToString(System.Globalization.CultureInfo.InvariantCulture))
        .Build();

    public ValueTask InitializeAsync() => _harness.InitializeAsync();

    public ValueTask DisposeAsync() => _harness.DisposeAsync();

    private DateTimeOffset Now => _harness.Time.GetUtcNow();

    [Fact]
    public async Task Rows_older_than_the_window_are_deleted_in_batches_and_newer_rows_stay()
    {
        var session = await _harness.AddSessionAsync();
        var old = Enumerable.Range(0, BatchSize * 2 + 1).Select(index => Resolved(session.LaneId, session.Id, Now - TimeSpan.FromDays(31) - TimeSpan.FromMinutes(index))).ToList();
        var recent = Resolved(session.LaneId, session.Id, Now - TimeSpan.FromDays(29));
        await _harness.CommitAsync(work =>
        {
            foreach (var row in old)
            {
                work.Store.ResolvedPendingInputs.Add(row);
            }

            work.Store.ResolvedPendingInputs.Add(recent);
        });

        await PruneAsync();

        var left = await _harness.LoadAsync((store, token) => store.ResolvedPendingInputs.ToListAsync(token));
        left.Select(row => row.Id).Should().Equal(recent.Id);
    }

    [Fact]
    public async Task Prune_without_old_rows_keeps_everything()
    {
        var session = await _harness.AddSessionAsync();
        var recent = Resolved(session.LaneId, session.Id, Now - TimeSpan.FromDays(1));
        await _harness.CommitAsync(work => work.Store.ResolvedPendingInputs.Add(recent));

        await PruneAsync();

        (await _harness.LoadAsync((store, token) => store.ResolvedPendingInputs.ToListAsync(token))).Should().ContainSingle();
    }

    [Fact]
    public void The_prune_filter_and_the_session_filter_use_the_initial_schema_indexes()
    {
        _harness.Explain(
                "SELECT id FROM resolved_pending_inputs WHERE resolved_at < @cutoff ORDER BY resolved_at LIMIT 500",
                new SQLiteParameter { Name = "@cutoff", Value = "2026-01-01T00:00:00.0000000+00:00" })
            .Should().Contain(detail => detail.Contains("ix_resolved_pending_inputs_resolved_at", StringComparison.Ordinal));
        _harness.Explain(
                "SELECT id FROM resolved_pending_inputs WHERE session_id = @session",
                new SQLiteParameter { Name = "@session", Value = Guid.NewGuid().ToString("D") })
            .Should().Contain(detail => detail.Contains("ix_resolved_pending_inputs_session_id", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(0, 500)]
    [InlineData(366, 500)]
    [InlineData(30, 0)]
    [InlineData(30, 10_001)]
    public void The_validator_rejects_values_out_of_range(int keepDays, int batchSize)
    {
        var options = new PendingInputPruneOptions { KeepResolved = TimeSpan.FromDays(keepDays), BatchSize = batchSize };

        new PendingInputPruneOptionsValidator().Validate(null, options).Failed.Should().BeTrue();
    }

    [Fact]
    public void The_validator_accepts_the_defaults()
    {
        new PendingInputPruneOptionsValidator().Validate(null, new PendingInputPruneOptions()).Succeeded.Should().BeTrue();
        _harness.Services.GetRequiredService<IOptions<PendingInputPruneOptions>>().Value.BatchSize.Should().Be(BatchSize);
    }

    private async Task PruneAsync()
    {
        await using var scope = _harness.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<PruneResolvedPendingInputs>().RunAsync(TestContext.Current.CancellationToken);
    }

    private ResolvedPendingInputRecord Resolved(Guid laneId, Guid sessionId, DateTimeOffset resolvedAt) => new()
    {
        Id = Guid.NewGuid(),
        SessionId = sessionId,
        LaneId = laneId,
        Kind = PendingInputKindContract.Approval,
        Source = PendingInputSourceContract.Hook,
        Status = PendingInputStatusContract.Answered,
        Action = PendingInputActionContract.RunCommand,
        CreatedAt = resolvedAt - TimeSpan.FromMinutes(1),
        ResolvedAt = resolvedAt
    };
}
