using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.IntegrationTests.Support;
using Laneforge.App.Jobs;
using Laneforge.App.Persistence.Operations;
using Laneforge.Git.Abstraction;
using Laneforge.Git.Exceptions;
using Laneforge.Git.Models.Changes;
using Laneforge.Git.Models.Commands;
using Laneforge.Git.Models.Transactions;
using Laneforge.Testing.Git;
using Laneforge.Testing.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Laneforge.App.IntegrationTests.Persistence;

public sealed class OperationJournalTests : IAsyncLifetime
{
    private const string Repository = "/repo";

    private readonly FakeGit _fake = new FakeGit().WithRepository(Repository);
    private ControlledGit _git = null!;
    private AppHarness _harness = null!;

    public async ValueTask InitializeAsync()
    {
        _git = new ControlledGit(_fake);
        _harness = AppHarness.Create()
            .WithServices(services =>
            {
                services.RemoveAll<IGit>();
                services.AddSingleton<IGit>(_git);
            })
            .WithoutOperationRecoveryJob()
            .Build();
        await _harness.InitializeAsync();
    }

    public async ValueTask DisposeAsync() => await _harness.DisposeAsync();

    [Fact]
    public async Task Git_step_is_journaled_and_recovery_undoes_it_after_a_crash()
    {
        await using var scope = _harness.Services.CreateAsyncScope();
        var work = scope.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>().Begin();
        await work.Git.In(Repository).CommitAsync(new GitCommitRequest("change", []), TestContext.Current.CancellationToken);

        var operation = _harness.OpenOperations().Should().ContainSingle().Subject;
        operation.State.Should().Be(OperationState.Preparing);
        _harness.WithConnection((store, connection) => store.Steps(connection, operation.Id, GitJournalPhase.Undo))
            .Select(step => step.Command).Should().Equal(GitCommand.Commit);

        _harness.Services.GetRequiredService<ActiveOperations>().Remove(operation.Id);
        await _harness.RecoverAsync();

        _fake.Undone.Should().Equal(new GitJournalEntry(GitCommand.Commit, GitJournalPhase.Undo, Repository));
        _harness.OpenOperations().Should().BeEmpty();
        await work.DisposeAsync();
        _fake.Undone.Should().HaveCount(1);
    }

    [Fact]
    public async Task Commit_runs_finalize_steps_and_deletes_the_operation()
    {
        await using var scope = _harness.Services.CreateAsyncScope();
        await using var work = scope.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>().Begin();
        await work.Git.In(Repository).Branch.CreateAsync("feature", "main", TestContext.Current.CancellationToken);
        work.Store.Repositories.Add(Seed.Repository());

        await work.CommitAsync(TestContext.Current.CancellationToken);

        _fake.Finalized.Should().Equal(new GitJournalEntry(GitCommand.UpdateRef, GitJournalPhase.Finalize, Repository));
        _fake.Undone.Should().BeEmpty();
        _harness.OpenOperations().Should().BeEmpty();
    }

    [Fact]
    public async Task Finalize_failure_keeps_the_commit_and_recovery_finishes_it()
    {
        _git.FinalizeFailure = _ => new InvalidOperationException("finalize failed");
        await using (var scope = _harness.Services.CreateAsyncScope())
        {
            await using var work = scope.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>().Begin();
            await work.Git.In(Repository).Branch.CreateAsync("feature", "main", TestContext.Current.CancellationToken);
            work.Store.Repositories.Add(Seed.Repository());
            await work.CommitAsync(TestContext.Current.CancellationToken);
        }

        (await _harness.ReadAsync(store => store.Repositories.Count())).Should().Be(1);
        var operation = _harness.OpenOperations().Should().ContainSingle().Subject;
        operation.State.Should().Be(OperationState.Committed);
        operation.Attempts.Should().Be(1);
        RecoveryRequested().Should().BeTrue();

        _git.FinalizeFailure = null;
        await _harness.RecoverAsync();

        _fake.Finalized.Should().ContainSingle();
        _harness.OpenOperations().Should().BeEmpty();
    }

    [Fact]
    public async Task Store_commit_failure_undoes_git_in_reverse_and_deletes_the_operation()
    {
        await using var scope = _harness.Services.CreateAsyncScope();
        await using var work = scope.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>().Begin();
        await work.Git.In(Repository).Branch.CreateAsync("feature", "main", TestContext.Current.CancellationToken);
        await work.Git.In(Repository).CommitAsync(new GitCommitRequest("change", []), TestContext.Current.CancellationToken);
        work.Store.Lanes.Add(Seed.Lane(Guid.NewGuid()));

        var act = () => work.CommitAsync(TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<LaneforgeException>();
        _fake.Undone.Select(entry => entry.Command).Should().Equal(GitCommand.Commit, GitCommand.UpdateRef);
        _fake.Finalized.Should().BeEmpty();
        _harness.OpenOperations().Should().BeEmpty();
    }

    [Fact]
    public async Task Blocked_undo_keeps_the_step_and_counts_the_attempt()
    {
        _git.UndoFailure = entry => new GitUndoBlockedException(entry, GitBlockReason.HeadMoved, "dirty worktree");
        await using (var scope = _harness.Services.CreateAsyncScope())
        {
            await using var work = scope.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>().Begin();
            await work.Git.In(Repository).CommitAsync(new GitCommitRequest("change", []), TestContext.Current.CancellationToken);
        }

        var operation = _harness.OpenOperations().Should().ContainSingle().Subject;
        operation.Attempts.Should().Be(1);
        RecoveryRequested().Should().BeTrue();
        operation.LastError.Should().Contain("dirty worktree");
        _harness.WithConnection((store, connection) => store.Steps(connection, operation.Id, GitJournalPhase.Undo)).Should().ContainSingle();

        await _harness.RecoverAsync();

        _harness.OpenOperations().Single().Attempts.Should().Be(2);
        _fake.Undone.Should().BeEmpty();
    }

    [Fact]
    public async Task Recovery_skips_active_operations()
    {
        await using var scope = _harness.Services.CreateAsyncScope();
        await using var work = scope.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>().Begin();
        await work.Git.In(Repository).CommitAsync(new GitCommitRequest("change", []), TestContext.Current.CancellationToken);

        await _harness.RecoverAsync();

        _fake.Undone.Should().BeEmpty();
        _harness.OpenOperations().Should().ContainSingle();
    }

    private bool RecoveryRequested() =>
        _harness.Services.GetRequiredService<JobTrigger<OperationRecovery>>().WaitAsync(TestContext.Current.CancellationToken).IsCompletedSuccessfully;
}
