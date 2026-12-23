using Laneforge.App.IntegrationTests.Sessions.Support;
using Laneforge.App.IntegrationTests.Support;
using Laneforge.App.Persistence;
using Laneforge.App.Tasks.Archive;
using Laneforge.App.Tasks.CheckItem;
using Laneforge.App.Tasks.Create;
using Laneforge.App.Tasks.Delete;
using Laneforge.App.Tasks.EmptyTrash;
using Laneforge.App.Tasks.Exceptions;
using Laneforge.App.Tasks.Get;
using Laneforge.App.Tasks.Labels.Delete;
using Laneforge.App.Tasks.Labels.List;
using Laneforge.App.Tasks.Lanes.Link;
using Laneforge.App.Tasks.Lanes.Unlink;
using Laneforge.App.Tasks.List;
using Laneforge.App.Tasks.ListArchived;
using Laneforge.App.Tasks.ListTrash;
using Laneforge.App.Tasks.Move;
using Laneforge.App.Tasks.Persistence;
using Laneforge.App.Tasks.Purge;
using Laneforge.App.Tasks.Restore;
using Laneforge.App.Tasks.Retention;
using Laneforge.App.Tasks.StartLane;
using Laneforge.App.Tasks.Unarchive;
using Laneforge.App.Tasks.Update;
using Laneforge.App.Workspaces.Lanes.Models;
using Laneforge.App.Workspaces.Repositories.Exceptions;
using Laneforge.App.Workspaces.Repositories.Models;
using Laneforge.Contracts.Events;
using Laneforge.Contracts.Tasks.Models;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Testing.Assertions;
using Laneforge.Testing.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.App.IntegrationTests.Tasks;

public sealed class TaskTests : IAsyncLifetime
{
    private readonly AppHarness _harness = AppHarness.Create().Build();
    private RepositoryRecord _repository = null!;
    private LaneRecord _lane = null!;

    public async ValueTask InitializeAsync()
    {
        await _harness.InitializeAsync();
        _repository = Seed.Repository();
        _lane = Seed.Lane(_repository.Id, "feature");
        await _harness.CommitAsync(work =>
        {
            work.Store.Repositories.Add(_repository);
            work.Store.RepositoryTaskPrefixes.Add(Seed.TaskPrefix(_repository.Id, "API"));
            work.Store.Lanes.Add(Seed.Lane(_repository.Id, "main", kind: LaneKind.Main));
            work.Store.Lanes.Add(_lane);
        });
    }

    public ValueTask DisposeAsync() => _harness.DisposeAsync();

    [Fact]
    public async Task Create_numbers_tasks_and_composes_the_key()
    {
        var first = await CreateAsync("First");
        var second = await CreateAsync("Second", labels: ["bug", "ui"]);

        first.Number.Should().Be(1);
        first.Key.Should().Be("API-1");
        first.Status.Should().Be(TaskStatusContract.Backlog);
        first.Revision.Should().Be(1);
        second.Number.Should().Be(2);
        second.Labels.Select(label => label.Name).Should().Equal("bug", "ui");
        (await _harness.QueryAsync(new GetTaskLabelsQuery(_repository.Id))).Should().HaveCount(2);
        _harness.ClientEvents.Should().HavePublished<TaskUpdated>(updated => updated.Task.Id == second.Id);
    }

    [Fact]
    public async Task Concurrent_creates_get_unique_consecutive_numbers()
    {
        var tasks = await Task.WhenAll(Enumerable.Range(0, 20).Select(index => CreateAsync($"Task {index}")));

        tasks.Select(task => task.Number).Should().BeEquivalentTo(Enumerable.Range(1, 20));
        var prefix = await _harness.LoadAsync((store, token) => store.RepositoryTaskPrefixes.FirstOrDefaultAsync(row => row.RepositoryId == _repository.Id, token));
        prefix!.NextNumber.Should().Be(21);
    }

    [Fact]
    public async Task Numbers_are_never_reused_after_purge()
    {
        var first = await CreateAsync("First");
        await _harness.SendAsync(new DeleteTaskCommand(first.Id, first.Revision));
        _harness.Time.Advance(TimeSpan.FromDays(15));
        await RunAsync<TaskTrashPurger>();

        var next = await CreateAsync("Next");

        next.Number.Should().Be(2);
    }

    [Fact]
    public async Task Create_needs_a_task_prefix()
    {
        var other = Seed.Repository("/other");
        await _harness.CommitAsync(work => work.Store.Repositories.Add(other));

        var act = () => _harness.SendAsync(new CreateTaskCommand(other.Id, "Task", null, null, null, null));

        (await act.Should().ThrowAsync<TaskPrefixRequiredException>()).Which.ErrorCode.Should().Be(ErrorCodes.TaskPrefixRequired);
    }

    [Fact]
    public async Task Update_with_a_stale_revision_conflicts_and_carries_the_current_task()
    {
        var task = await CreateAsync("Task");
        var updated = await _harness.SendAsync(new UpdateTaskCommand(task.Id, task.Revision, "Renamed", "Body", TaskPriorityContract.High, ["x"]));

        var stale = () => _harness.SendAsync(new UpdateTaskCommand(task.Id, task.Revision, "Lost", null, null, null));

        updated.Title.Should().Be("Renamed");
        updated.Priority.Should().Be(TaskPriorityContract.High);
        updated.Revision.Should().Be(task.Revision + 1);
        var conflict = (await stale.Should().ThrowAsync<TaskRevisionConflictException>()).Which;
        conflict.ErrorCode.Should().Be(ErrorCodes.TaskRevisionConflict);
        conflict.Current.Title.Should().Be("Renamed");
        conflict.Current.Revision.Should().Be(updated.Revision);
    }

    [Fact]
    public async Task Update_replaces_the_labels()
    {
        var task = await CreateAsync("Task", labels: ["a", "b"]);

        var updated = await _harness.SendAsync(new UpdateTaskCommand(task.Id, task.Revision, null, null, null, ["b", "c"]));

        updated.Labels.Select(label => label.Name).Should().Equal("b", "c");
    }

    [Fact]
    public async Task Move_places_the_task_between_its_neighbours_and_writes_only_the_moved_row()
    {
        var a = await CreateAsync("A", TaskStatusContract.Todo);
        var b = await CreateAsync("B", TaskStatusContract.Todo);
        var c = await CreateAsync("C", TaskStatusContract.Backlog);
        var before = await ListAsync();

        var moved = await _harness.SendAsync(new MoveTaskCommand(c.Id, c.Revision, TaskStatusContract.Todo, b.Id, a.Id));

        moved.Status.Should().Be(TaskStatusContract.Todo);
        (await ListAsync()).Where(task => task.Status == TaskStatusContract.Todo).Select(task => task.Title).Should().Equal("B", "C", "A");
        var after = await ListAsync();
        after.Single(task => task.Id == a.Id).Revision.Should().Be(before.Single(task => task.Id == a.Id).Revision);
        after.Single(task => task.Id == b.Id).Revision.Should().Be(before.Single(task => task.Id == b.Id).Revision);
    }

    [Fact]
    public async Task Move_to_an_empty_column_or_to_the_ends_keeps_the_order()
    {
        var a = await CreateAsync("A");
        var b = await CreateAsync("B");
        var c = await CreateAsync("C");

        await _harness.SendAsync(new MoveTaskCommand(c.Id, c.Revision, TaskStatusContract.Backlog, a.Id, null));
        var current = (await ListAsync()).Single(task => task.Id == b.Id);
        await _harness.SendAsync(new MoveTaskCommand(b.Id, current.Revision, TaskStatusContract.Backlog, null, null));
        var done = await _harness.SendAsync(new MoveTaskCommand(a.Id, (await GetAsync(a.Id)).Revision, TaskStatusContract.Done, null, null));

        (await ListAsync()).Where(task => task.Status == TaskStatusContract.Backlog).Select(task => task.Title).Should().Equal("B", "C");
        done.Status.Should().Be(TaskStatusContract.Done);
        done.StatusChangedAt.Should().Be(_harness.Time.GetUtcNow());
    }

    [Fact]
    public async Task Check_item_toggles_a_checklist_line()
    {
        var task = await _harness.SendAsync(new CreateTaskCommand(_repository.Id, "Task", "- [ ] one\n- [ ] two", null, null, null));

        var checkedTask = await _harness.SendAsync(new CheckTaskItemCommand(task.Id, 1, true));
        var missing = () => _harness.SendAsync(new CheckTaskItemCommand(task.Id, 2, true));

        checkedTask.Description.Should().Be("- [ ] one\n- [x] two");
        checkedTask.Checklist.Should().Be(new TaskChecklistContract(1, 2));
        checkedTask.Revision.Should().Be(task.Revision + 1);
        (await missing.Should().ThrowAsync<TaskChecklistItemNotFoundException>()).Which.ErrorCode.Should().Be(ErrorCodes.TaskChecklistItemNotFound);
    }

    [Fact]
    public async Task Concurrent_check_items_lose_no_update()
    {
        var task = await _harness.SendAsync(new CreateTaskCommand(_repository.Id, "Task", string.Join('\n', Enumerable.Repeat("- [ ] item", 10)), null, null, null));

        await Task.WhenAll(Enumerable.Range(0, 10).Select(index => _harness.SendAsync(new CheckTaskItemCommand(task.Id, index, true))));

        (await GetAsync(task.Id)).Checklist.Should().Be(new TaskChecklistContract(10, 10));
    }

    [Fact]
    public async Task Archive_delete_restore_and_unarchive_move_between_lists()
    {
        var task = await CreateAsync("Task");

        var archived = await _harness.SendAsync(new ArchiveTaskCommand(task.Id, task.Revision));
        (await ListAsync()).Should().BeEmpty();
        (await _harness.QueryAsync(new GetArchivedTasksQuery(null, null, 10))).Items.Should().ContainSingle(item => item.Id == task.Id);
        _harness.ClientEvents.Should().HavePublished<TaskRemoved>(removed => removed.TaskId == task.Id);

        var unarchived = await _harness.SendAsync(new UnarchiveTaskCommand(task.Id, archived.Revision));
        var deleted = await _harness.SendAsync(new DeleteTaskCommand(task.Id, unarchived.Revision));
        (await _harness.QueryAsync(new GetTrashedTasksQuery(null, null, 10))).Items.Should().ContainSingle(item => item.Id == task.Id);

        var restored = await _harness.SendAsync(new RestoreTaskCommand(task.Id, deleted.Revision));
        restored.DeletedAt.Should().BeNull();
        (await ListAsync()).Should().ContainSingle(item => item.Id == task.Id);
    }

    [Fact]
    public async Task Archived_pages_follow_the_cursor()
    {
        for (var index = 0; index < 5; index++)
        {
            var task = await CreateAsync($"Task {index}");
            _harness.Time.Advance(TimeSpan.FromMinutes(1));
            await _harness.SendAsync(new ArchiveTaskCommand(task.Id, task.Revision));
        }

        var first = await _harness.QueryAsync(new GetArchivedTasksQuery(_repository.Id, null, 2));
        var second = await _harness.QueryAsync(new GetArchivedTasksQuery(_repository.Id, first.NextCursor, 2));
        var third = await _harness.QueryAsync(new GetArchivedTasksQuery(_repository.Id, second.NextCursor, 2));

        first.Items.Select(task => task.Title).Should().Equal("Task 4", "Task 3");
        second.Items.Select(task => task.Title).Should().Equal("Task 2", "Task 1");
        third.Items.Select(task => task.Title).Should().Equal("Task 0");
        third.NextCursor.Should().BeNull();
    }

    [Fact]
    public async Task Archive_job_archives_closed_tasks_after_14_days()
    {
        var done = await CreateAsync("Done", TaskStatusContract.Done);
        var cancelled = await CreateAsync("Cancelled", TaskStatusContract.Cancelled);
        var open = await CreateAsync("Open", TaskStatusContract.Todo);
        _harness.Time.Advance(TimeSpan.FromDays(13));
        var recent = await CreateAsync("Recent", TaskStatusContract.Done);
        await RunAsync<TaskArchiver>();
        (await ListAsync()).Should().HaveCount(4);

        _harness.Time.Advance(TimeSpan.FromDays(1));
        await RunAsync<TaskArchiver>();

        (await ListAsync()).Select(task => task.Id).Should().BeEquivalentTo([open.Id, recent.Id]);
        (await GetAsync(done.Id)).ArchivedAt.Should().Be(_harness.Time.GetUtcNow());
        (await GetAsync(cancelled.Id)).ArchivedAt.Should().NotBeNull();
        _harness.ClientEvents.Should().HavePublished<TaskRemoved>(removed => removed.TaskId == done.Id);
    }

    [Fact]
    public async Task Purge_job_removes_deleted_tasks_with_their_links_after_14_days()
    {
        var task = await CreateAsync("Task", labels: ["bug"]);
        var linked = await _harness.SendAsync(new LinkTaskLaneCommand(task.Id, _lane.Id));
        await _harness.SendAsync(new DeleteTaskCommand(task.Id, linked.Revision));
        _harness.Time.Advance(TimeSpan.FromDays(13));
        await RunAsync<TaskTrashPurger>();
        (await _harness.QueryAsync(new GetTrashedTasksQuery(null, null, 10))).Items.Should().ContainSingle();

        _harness.Time.Advance(TimeSpan.FromDays(2));
        await RunAsync<TaskTrashPurger>();

        (await _harness.QueryAsync(new GetTrashedTasksQuery(null, null, 10))).Items.Should().BeEmpty();
        (await _harness.LoadAsync((store, token) => store.TaskLanes.CountAsync(token))).Should().Be(0);
        (await _harness.LoadAsync((store, token) => store.TaskLabelAssignments.CountAsync(token))).Should().Be(0);
        (await _harness.QueryAsync(new GetTaskLabelsQuery(_repository.Id))).Should().ContainSingle();
    }

    [Fact]
    public async Task Link_lane_adds_the_lane_once_and_rejects_a_second_task()
    {
        var task = await CreateAsync("Task");
        var other = await CreateAsync("Other");

        var linked = await _harness.SendAsync(new LinkTaskLaneCommand(task.Id, _lane.Id));
        var again = await _harness.SendAsync(new LinkTaskLaneCommand(task.Id, _lane.Id));
        var taken = () => _harness.SendAsync(new LinkTaskLaneCommand(other.Id, _lane.Id));

        linked.LaneIds.Should().Equal(_lane.Id);
        again.Revision.Should().Be(linked.Revision);
        (await taken.Should().ThrowAsync<TaskLaneTakenException>()).Which.ErrorCode.Should().Be(ErrorCodes.TaskLaneTaken);

        var unlinked = await _harness.SendAsync(new UnlinkTaskLaneCommand(task.Id, _lane.Id));
        unlinked.LaneIds.Should().BeEmpty();
    }

    [Fact]
    public async Task Tasks_started_together_share_a_lane_and_unlink_one_at_a_time()
    {
        var first = await CreateAsync("First");
        var second = await CreateAsync("Second");
        var other = await CreateAsync("Other");

        var started = await _harness.SendAsync(new StartTaskLaneCommand([first.Id, second.Id], null, null, null, null, null, LaneId: _lane.Id, StartAgent: false));
        var taken = () => _harness.SendAsync(new LinkTaskLaneCommand(other.Id, _lane.Id));

        started.Tasks.Should().AllSatisfy(task => task.LaneIds.Should().Equal(_lane.Id));
        (await taken.Should().ThrowAsync<TaskLaneTakenException>()).Which.ErrorCode.Should().Be(ErrorCodes.TaskLaneTaken);

        var unlinked = await _harness.SendAsync(new UnlinkTaskLaneCommand(first.Id, _lane.Id));

        unlinked.LaneIds.Should().BeEmpty();
        (await GetAsync(second.Id)).LaneIds.Should().Equal(_lane.Id);
        var again = () => _harness.SendAsync(new UnlinkTaskLaneCommand(first.Id, _lane.Id));
        (await again.Should().ThrowAsync<TaskLaneNotLinkedException>()).Which.ErrorCode.Should().Be(ErrorCodes.TaskLaneNotLinked);
    }

    [Fact]
    public async Task Tasks_started_together_keep_the_request_order_even_with_identical_link_times()
    {
        var created = new[] { await CreateAsync("One"), await CreateAsync("Two"), await CreateAsync("Three") };
        var requested = created.OrderByDescending(task => task.Id).Select(task => task.Id).ToArray();

        var started = await _harness.SendAsync(new StartTaskLaneCommand(requested, null, null, null, null, null, LaneId: _lane.Id, StartAgent: false));

        started.Tasks.Select(task => task.Id).Should().Equal(requested);
        var links = await _harness.LoadAsync((store, token) => store.TaskLanes.Where(link => link.LaneId == _lane.Id).ToListAsync(token));
        links.Select(link => link.LinkedAt).Distinct().Should().ContainSingle();
        links.OrderBy(link => link.Position).Select(link => (link.TaskId, link.Position)).Should().Equal((requested[0], 0), (requested[1], 1), (requested[2], 2));
        (await _harness.LoadAsync((store, token) => store.LinkedToLaneAsync(_lane.Id, token))).Select(task => task.Id).Should().Equal(requested);
    }

    [Fact]
    public async Task Tasks_added_to_a_lane_later_come_after_the_linked_ones()
    {
        var first = await CreateAsync("First");
        var second = await CreateAsync("Second");
        var later = await CreateAsync("Later");
        await _harness.SendAsync(new StartTaskLaneCommand([first.Id, second.Id], null, null, null, null, null, LaneId: _lane.Id, StartAgent: false));

        var started = await _harness.SendAsync(new StartTaskLaneCommand([later.Id, first.Id, second.Id], null, null, null, null, null, LaneId: _lane.Id, StartAgent: false));

        started.Task.Id.Should().Be(later.Id);
        started.Tasks.Select(task => task.Id).Should().Equal(first.Id, second.Id, later.Id);
        (await PositionsAsync()).Should().Equal((first.Id, 0), (second.Id, 1), (later.Id, 2));
    }

    [Fact]
    public async Task A_single_link_after_a_stale_one_takes_the_next_position()
    {
        var archived = await CreateAsync("Archived");
        var task = await CreateAsync("Task");
        var linked = await _harness.SendAsync(new LinkTaskLaneCommand(archived.Id, _lane.Id));
        await _harness.SendAsync(new ArchiveTaskCommand(archived.Id, linked.Revision));

        await _harness.SendAsync(new LinkTaskLaneCommand(task.Id, _lane.Id));

        (await PositionsAsync()).Should().Equal((task.Id, 1));
    }

    [Fact]
    public async Task Concurrent_links_to_one_lane_let_exactly_one_task_win()
    {
        var tasks = new List<TaskContract>();
        for (var index = 0; index < 8; index++)
        {
            tasks.Add(await CreateAsync($"Task {index}"));
        }

        var attempts = tasks.Select(task => Task.Run(() => _harness.SendAsync(new LinkTaskLaneCommand(task.Id, _lane.Id)))).ToList();
        await Task.WhenAll(attempts).ContinueWith(static _ => { }, TaskScheduler.Default);

        attempts.Count(attempt => attempt.IsCompletedSuccessfully).Should().Be(1);
        attempts.Where(attempt => attempt.IsFaulted).Should().AllSatisfy(attempt => attempt.Exception!.InnerException.Should().BeOfType<TaskLaneTakenException>());
        var winner = (await attempts.Single(attempt => attempt.IsCompletedSuccessfully)).Id;
        (await PositionsAsync()).Should().Equal((winner, 0));
    }

    [Fact]
    public async Task A_start_with_several_tasks_and_a_concurrent_link_never_both_win()
    {
        for (var round = 0; round < 10; round++)
        {
            var lane = Seed.Lane(_repository.Id, $"race-{round}");
            await _harness.CommitAsync(work => work.Store.Lanes.Add(lane));
            var first = await CreateAsync($"First {round}");
            var second = await CreateAsync($"Second {round}");
            var other = await CreateAsync($"Other {round}");

            var start = Task.Run(() => _harness.SendAsync(new StartTaskLaneCommand([first.Id, second.Id], null, null, null, null, null, LaneId: lane.Id, StartAgent: false)));
            var link = Task.Run(() => _harness.SendAsync(new LinkTaskLaneCommand(other.Id, lane.Id)));
            await Task.WhenAll(start, link).ContinueWith(static _ => { }, TaskScheduler.Default);

            (start.IsCompletedSuccessfully ^ link.IsCompletedSuccessfully).Should().BeTrue();
            var failed = start.IsFaulted ? start : (Task)link;
            failed.Exception!.InnerException.Should().BeOfType<TaskLaneTakenException>();
            var linked = await _harness.LoadAsync((store, token) => store.TaskLanes.Where(row => row.LaneId == lane.Id).ToListAsync(token));
            linked.OrderBy(row => row.Position).Select(row => row.TaskId).Should().Equal(start.IsCompletedSuccessfully ? [first.Id, second.Id] : [other.Id]);
        }
    }

    [Fact]
    public async Task Restoring_a_closed_task_from_the_trash_restarts_its_archive_timer()
    {
        var task = await CreateAsync("Done", TaskStatusContract.Done);
        var deleted = await _harness.SendAsync(new DeleteTaskCommand(task.Id, task.Revision));
        _harness.Time.Advance(TimeSpan.FromDays(10));

        var restored = await _harness.SendAsync(new RestoreTaskCommand(task.Id, deleted.Revision));
        var restoredAt = _harness.Time.GetUtcNow();
        _harness.Time.Advance(TimeSpan.FromDays(5));
        await RunAsync<TaskArchiver>();

        restored.StatusChangedAt.Should().Be(restoredAt);
        (await ListAsync()).Should().ContainSingle(item => item.Id == task.Id);
    }

    [Fact]
    public async Task Purge_deletes_a_trashed_task_permanently_and_refuses_an_active_one()
    {
        var task = await CreateAsync("Task", labels: ["bug"]);
        var active = await CreateAsync("Active");
        var linked = await _harness.SendAsync(new LinkTaskLaneCommand(task.Id, _lane.Id));
        await _harness.SendAsync(new DeleteTaskCommand(task.Id, linked.Revision));

        await _harness.SendAsync(new PurgeTaskCommand(task.Id));
        var refused = () => _harness.SendAsync(new PurgeTaskCommand(active.Id));

        (await _harness.QueryAsync(new GetTrashedTasksQuery(null, null, 10))).Items.Should().BeEmpty();
        (await _harness.LoadAsync((store, token) => store.TaskLanes.CountAsync(token))).Should().Be(0);
        (await refused.Should().ThrowAsync<TaskNotInTrashException>()).Which.ErrorCode.Should().Be(ErrorCodes.TaskNotInTrash);
        (await ListAsync()).Should().ContainSingle(item => item.Id == active.Id);
    }

    [Fact]
    public async Task Empty_trash_removes_only_trashed_tasks()
    {
        var first = await CreateAsync("First");
        var second = await CreateAsync("Second");
        var kept = await CreateAsync("Kept");
        await _harness.SendAsync(new DeleteTaskCommand(first.Id, first.Revision));
        await _harness.SendAsync(new DeleteTaskCommand(second.Id, second.Revision));

        var removed = await _harness.SendAsync(new EmptyTaskTrashCommand(_repository.Id));

        removed.Should().Be(2);
        (await _harness.QueryAsync(new GetTrashedTasksQuery(null, null, 10))).Items.Should().BeEmpty();
        (await ListAsync()).Select(item => item.Id).Should().Equal(kept.Id);
    }

    [Fact]
    public async Task A_lane_of_an_archived_or_trashed_task_can_be_linked_to_another_task()
    {
        var archived = await CreateAsync("Archived");
        var task = await CreateAsync("Task");
        var linked = await _harness.SendAsync(new LinkTaskLaneCommand(archived.Id, _lane.Id));
        await _harness.SendAsync(new ArchiveTaskCommand(archived.Id, linked.Revision));

        var relinked = await _harness.SendAsync(new LinkTaskLaneCommand(task.Id, _lane.Id));

        relinked.LaneIds.Should().Equal(_lane.Id);
        (await GetAsync(archived.Id)).LaneIds.Should().BeEmpty();
    }

    [Fact]
    public async Task Move_after_a_neighbour_that_left_the_column_lands_at_the_bottom()
    {
        var gone = await CreateAsync("Gone", TaskStatusContract.Todo);
        var first = await CreateAsync("First", TaskStatusContract.Todo);
        var moved = await CreateAsync("Moved");
        await _harness.SendAsync(new ArchiveTaskCommand(gone.Id, gone.Revision));

        await _harness.SendAsync(new MoveTaskCommand(moved.Id, moved.Revision, TaskStatusContract.Todo, gone.Id, null));

        (await ListAsync()).Where(item => item.Status == TaskStatusContract.Todo).Select(item => item.Id).Should().Equal(first.Id, moved.Id);
    }

    [Fact]
    public async Task Deleting_a_label_removes_it_from_tasks()
    {
        var task = await CreateAsync("Task", labels: ["bug"]);

        await _harness.SendAsync(new DeleteTaskLabelCommand(task.Labels[0].Id));

        (await GetAsync(task.Id)).Labels.Should().BeEmpty();
    }

    private Task<TaskContract> CreateAsync(string title, TaskStatusContract? status = null, IReadOnlyList<string>? labels = null) =>
        _harness.SendAsync(new CreateTaskCommand(_repository.Id, title, null, status, null, labels));

    private async Task<IReadOnlyList<(Guid TaskId, int Position)>> PositionsAsync()
    {
        var links = await _harness.LoadAsync((store, token) => store.TaskLanes.Where(link => link.LaneId == _lane.Id).ToListAsync(token));
        return [.. links.OrderBy(link => link.Position).Select(link => (link.TaskId, link.Position))];
    }

    private Task<TaskContract> GetAsync(Guid taskId) => _harness.QueryAsync(new GetTaskQuery(taskId));

    private Task<IReadOnlyList<TaskContract>> ListAsync() => _harness.QueryAsync(new GetTasksQuery(_repository.Id));

    private async Task RunAsync<TJob>()
        where TJob : class, Laneforge.App.Abstraction.Jobs.IJobService
    {
        await using var scope = _harness.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<TJob>().RunAsync(TestContext.Current.CancellationToken);
    }
}
