using Laneforge.App.IntegrationTests.Sessions.Support;
using Laneforge.App.IntegrationTests.Support;
using Laneforge.App.Persistence;
using Laneforge.App.Tasks.Create;
using Laneforge.App.Tasks.Delete;
using Laneforge.App.Tasks.Get;
using Laneforge.App.Workspaces.Lanes.Models;
using Laneforge.App.Workspaces.Repositories.Exceptions;
using Laneforge.App.Workspaces.Repositories.List;
using Laneforge.App.Workspaces.Repositories.Models;
using Laneforge.App.Workspaces.Repositories.Remove;
using Laneforge.App.Workspaces.Repositories.TaskPrefixes.Add;
using Laneforge.App.Workspaces.Repositories.TaskPrefixes.List;
using Laneforge.App.Workspaces.Repositories.TaskPrefixes.MakeDefault;
using Laneforge.App.Workspaces.Repositories.TaskPrefixes.Remove;
using Laneforge.Contracts.Events;
using Laneforge.Contracts.Tasks.Models;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Testing.Assertions;
using Laneforge.Testing.Hosting;

namespace Laneforge.App.IntegrationTests.Tasks;

public sealed class TaskPrefixTests : IAsyncLifetime
{
    private readonly AppHarness _harness = AppHarness.Create().Build();
    private RepositoryRecord _repository = null!;

    public async ValueTask InitializeAsync()
    {
        await _harness.InitializeAsync();
        _repository = await AddRepositoryAsync("/repo");
    }

    public ValueTask DisposeAsync() => _harness.DisposeAsync();

    [Fact]
    public async Task The_first_prefix_becomes_the_default_and_later_ones_keep_their_order()
    {
        var first = await AddAsync(" web ");
        var second = await AddAsync("ui");
        var again = await AddAsync("UI");

        first.TaskPrefix.Should().Be("WEB");
        first.TaskPrefixes.Should().Equal("WEB");
        second.TaskPrefix.Should().Be("WEB");
        second.TaskPrefixes.Should().Equal("WEB", "UI");
        again.TaskPrefixes.Should().Equal("WEB", "UI");
        (await _harness.QueryAsync(new GetRepositoriesQuery())).Single().TaskPrefixes.Should().Equal("WEB", "UI");
    }

    [Fact]
    public async Task Prefixes_are_validated_and_unique_across_repositories()
    {
        await AddAsync("WEB");
        var other = await AddRepositoryAsync("/other");

        var taken = () => _harness.SendAsync(new AddTaskPrefixCommand(other.Id, "web"));
        var invalid = () => _harness.SendAsync(new AddTaskPrefixCommand(other.Id, "TOOLONG1"));

        (await taken.Should().ThrowAsync<TaskPrefixTakenException>()).Which.ErrorCode.Should().Be(ErrorCodes.TaskPrefixTaken);
        (await invalid.Should().ThrowAsync<LaneforgeException>()).Which.ErrorCode.Should().Be(ErrorCodes.ValidationFailed);
    }

    [Fact]
    public async Task A_removed_repository_frees_its_prefixes()
    {
        await AddAsync("WEB");
        var other = await AddRepositoryAsync("/other");
        await _harness.SendAsync(new RemoveRepositoryCommand(_repository.Id));

        var added = await _harness.SendAsync(new AddTaskPrefixCommand(other.Id, "WEB"));

        added.TaskPrefix.Should().Be("WEB");
    }

    [Fact]
    public async Task Each_prefix_numbers_its_own_tasks_and_new_tasks_use_the_default()
    {
        await AddAsync("WEB");
        await AddAsync("UI");

        var web = await CreateAsync("First");
        var ui = await CreateAsync("Second", "ui");
        var nextWeb = await CreateAsync("Third");

        web.Key.Should().Be("WEB-1");
        ui.Key.Should().Be("UI-1");
        nextWeb.Key.Should().Be("WEB-2");
    }

    [Fact]
    public async Task Creating_with_a_prefix_of_another_repository_is_not_found()
    {
        await AddAsync("WEB");
        var other = await AddRepositoryAsync("/other");
        await _harness.SendAsync(new AddTaskPrefixCommand(other.Id, "OPS"));

        var act = () => CreateAsync("Task", "OPS");

        (await act.Should().ThrowAsync<TaskPrefixNotFoundException>()).Which.ErrorCode.Should().Be(ErrorCodes.TaskPrefixNotFound);
    }

    [Fact]
    public async Task Make_default_switches_the_prefix_of_new_tasks()
    {
        await AddAsync("WEB");
        await AddAsync("UI");

        var repository = await _harness.SendAsync(new MakeDefaultTaskPrefixCommand(_repository.Id, "ui"));
        var task = await CreateAsync("Task");
        var missing = () => _harness.SendAsync(new MakeDefaultTaskPrefixCommand(_repository.Id, "OPS"));

        repository.TaskPrefix.Should().Be("UI");
        task.Key.Should().Be("UI-1");
        (await missing.Should().ThrowAsync<TaskPrefixNotFoundException>()).Which.ErrorCode.Should().Be(ErrorCodes.TaskPrefixNotFound);
        var rows = await _harness.LoadAsync((store, token) => store.RepositoryTaskPrefixes.Where(row => row.RepositoryId == _repository.Id).ToListAsync(token));
        rows.Should().ContainSingle(row => row.IsDefault).Which.Prefix.Should().Be("UI");
    }

    [Fact]
    public async Task Removing_a_prefix_moves_its_tasks_to_the_default_with_new_numbers()
    {
        await AddAsync("WEB");
        await AddAsync("UI");
        await CreateAsync("Web one");
        var first = await CreateAsync("Ui one", "UI");
        var second = await CreateAsync("Ui two", "UI");
        await _harness.SendAsync(new DeleteTaskCommand(second.Id, second.Revision));

        var repository = await _harness.SendAsync(new RemoveTaskPrefixCommand(_repository.Id, "ui"));

        repository.TaskPrefixes.Should().Equal("WEB");
        var moved = await _harness.QueryAsync(new GetTaskQuery(first.Id));
        moved.Key.Should().Be("WEB-2");
        moved.Revision.Should().Be(first.Revision + 1);
        var trashed = await _harness.LoadAsync((store, token) => store.Tasks.FirstOrDefaultAsync(row => row.Id == second.Id, token));
        trashed!.Prefix.Should().Be("WEB");
        trashed.Number.Should().Be(3);
        _harness.ClientEvents.Should().HavePublished<TaskUpdated>(updated => updated.Task.Id == first.Id && updated.Task.Key == "WEB-2");
        (await CreateAsync("Next")).Key.Should().Be("WEB-4");
    }

    [Fact]
    public async Task A_prefix_added_again_continues_its_numbers()
    {
        await AddAsync("WEB");
        await AddAsync("UI");
        await CreateAsync("Ui one", "UI");
        await CreateAsync("Ui two", "UI");
        await _harness.SendAsync(new RemoveTaskPrefixCommand(_repository.Id, "UI"));

        await AddAsync("UI");
        var third = await CreateAsync("Ui three", "UI");
        await _harness.SendAsync(new RemoveTaskPrefixCommand(_repository.Id, "UI"));
        await AddAsync("UI");
        var fourth = await CreateAsync("Ui four", "UI");

        third.Key.Should().Be("UI-3");
        fourth.Key.Should().Be("UI-4");
    }

    [Fact]
    public async Task A_prefix_taken_over_by_another_repository_continues_its_numbers()
    {
        await AddAsync("WEB");
        await AddAsync("UI");
        await CreateAsync("Web one");
        await CreateAsync("Ui one", "UI");
        var other = await AddRepositoryAsync("/other");
        await _harness.SendAsync(new RemoveTaskPrefixCommand(_repository.Id, "UI"));
        await _harness.SendAsync(new AddTaskPrefixCommand(other.Id, "UI"));
        await _harness.SendAsync(new RemoveRepositoryCommand(_repository.Id));
        await _harness.SendAsync(new AddTaskPrefixCommand(other.Id, "WEB"));

        var ui = await _harness.SendAsync(new CreateTaskCommand(other.Id, "Ui", null, null, null, null, "UI"));
        var web = await _harness.SendAsync(new CreateTaskCommand(other.Id, "Web", null, null, null, null, "WEB"));

        ui.Key.Should().Be("UI-2");
        web.Key.Should().Be("WEB-3");
    }

    [Fact]
    public async Task The_default_prefix_cannot_be_removed_while_others_exist()
    {
        await AddAsync("WEB");
        await AddAsync("UI");

        var act = () => _harness.SendAsync(new RemoveTaskPrefixCommand(_repository.Id, "WEB"));

        (await act.Should().ThrowAsync<TaskPrefixIsDefaultException>()).Which.ErrorCode.Should().Be(ErrorCodes.TaskPrefixIsDefault);
    }

    [Fact]
    public async Task The_last_prefix_can_be_removed_only_without_tasks()
    {
        await AddAsync("WEB");
        var removed = await _harness.SendAsync(new RemoveTaskPrefixCommand(_repository.Id, "WEB"));
        await AddAsync("UI");
        var task = await CreateAsync("Task");
        await _harness.SendAsync(new DeleteTaskCommand(task.Id, task.Revision));

        var act = () => _harness.SendAsync(new RemoveTaskPrefixCommand(_repository.Id, "UI"));

        removed.TaskPrefix.Should().BeNull();
        removed.TaskPrefixes.Should().BeEmpty();
        (await act.Should().ThrowAsync<TaskPrefixInUseException>()).Which.ErrorCode.Should().Be(ErrorCodes.TaskPrefixInUse);
    }

    [Fact]
    public async Task Removing_an_unknown_prefix_is_not_found()
    {
        await AddAsync("WEB");

        var act = () => _harness.SendAsync(new RemoveTaskPrefixCommand(_repository.Id, "OPS"));

        (await act.Should().ThrowAsync<TaskPrefixNotFoundException>()).Which.ErrorCode.Should().Be(ErrorCodes.TaskPrefixNotFound);
    }

    [Fact]
    public async Task The_prefix_list_counts_the_tasks_of_each_prefix()
    {
        await AddAsync("WEB");
        await AddAsync("UI");
        await AddAsync("OPS");
        await CreateAsync("One");
        await CreateAsync("Two");
        var trashed = await CreateAsync("Three", "UI");
        await _harness.SendAsync(new DeleteTaskCommand(trashed.Id, trashed.Revision));

        var prefixes = await _harness.QueryAsync(new GetTaskPrefixesQuery(_repository.Id));

        prefixes.Should().Equal(
            new RepositoryTaskPrefixContract("WEB", true, 2, 1, 2),
            new RepositoryTaskPrefixContract("UI", false, 1, 1, 1),
            new RepositoryTaskPrefixContract("OPS", false, 0, null, null));
    }

    private Task<RepositoryContract> AddAsync(string prefix) =>
        _harness.SendAsync(new AddTaskPrefixCommand(_repository.Id, prefix));

    private Task<TaskContract> CreateAsync(string title, string? prefix = null) =>
        _harness.SendAsync(new CreateTaskCommand(_repository.Id, title, null, null, null, null, prefix));

    private async Task<RepositoryRecord> AddRepositoryAsync(string path)
    {
        var repository = Seed.Repository(path);
        await _harness.CommitAsync(work =>
        {
            work.Store.Repositories.Add(repository);
            work.Store.Lanes.Add(Seed.Lane(repository.Id, "main", kind: LaneKind.Main));
        });
        return repository;
    }
}
