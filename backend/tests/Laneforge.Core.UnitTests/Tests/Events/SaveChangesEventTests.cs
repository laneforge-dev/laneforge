using Laneforge.Core.Events;
using Laneforge.Core.Store.Exceptions;
using Laneforge.Core.Store.Sqlite;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Core.UnitTests.Tests.Events;

public sealed class SaveChangesEventTests : StoreTestingBase
{
    private readonly ServiceCollection _services = new();
    private readonly RecordingLogger<EventDispatcher> _logger = new();
    private readonly EventCollection _events = new();
    private readonly List<string> _handled = [];

    [Fact]
    public async Task SaveChangesAsync_Should_DispatchEvents_When_ChangesAreCommitted()
    {
        var session = StoreFactory.NewSession();
        AgentSession? storedWhenHandled = null;
        Handle(async _ =>
        {
            using var verify = CreateDatabase();
            storedWhenHandled = await verify.AgentSessions.FindAsync(session.Id, CurrentCancellationToken);
        });
        using var database = CreateEventDatabase();

        database.AgentSessions.Add(session);
        _events.AddEvent(new TestEvent("added"));
        await database.SaveChangesAsync(CurrentCancellationToken);

        storedWhenHandled.Should().Be(session);
    }

    [Fact]
    public async Task AddEvent_Should_NotDispatch_When_ChangesAreNotSaved()
    {
        Record("handler");
        using var database = CreateEventDatabase();

        _events.AddEvent(new TestEvent("pending"));

        _handled.Should().BeEmpty();
    }

    [Fact]
    public async Task SaveChangesAsync_Should_DiscardEvents_When_CommitFails()
    {
        Record("handler");
        using var database = CreateEventDatabase();
        database.ObservedLogCursors.Add(new ObservedLogCursor("/tmp/log.jsonl", Guid.NewGuid(), 0, 0, StoreFactory.At(1)));
        _events.AddEvent(new TestEvent("failed"));

        var save = () => database.SaveChangesAsync(CurrentCancellationToken);
        await save.Should().ThrowAsync<StoreException>();
        await database.SaveChangesAsync(CurrentCancellationToken);

        _handled.Should().BeEmpty();
    }

    [Fact]
    public async Task SaveChangesAsync_Should_DispatchEvents_When_ThereAreNoDatabaseChanges()
    {
        Record("handler");
        using var database = CreateEventDatabase();

        _events.AddEvent(new TestEvent("only"));
        await database.SaveChangesAsync(CurrentCancellationToken);

        _handled.Should().Equal("handler:only");
    }

    [Fact]
    public async Task SaveChangesAsync_Should_RunHandlersInOrder_When_SeveralHandleOneEvent()
    {
        Record("first");
        Record("second");
        using var database = CreateEventDatabase();

        _events.AddEvent(new TestEvent("one"));
        _events.AddEvent(new TestEvent("two"));
        await database.SaveChangesAsync(CurrentCancellationToken);

        _handled.Should().Equal("first:one", "second:one", "first:two", "second:two");
    }

    [Fact]
    public async Task SaveChangesAsync_Should_LogAndRunTheRest_When_AHandlerFails()
    {
        var failure = new InvalidOperationException("handler failed");
        Handle(_ => ValueTask.FromException(failure));
        Record("after");
        using var database = CreateEventDatabase();

        _events.AddEvent(new TestEvent("one"));
        await database.SaveChangesAsync(CurrentCancellationToken);

        _handled.Should().Equal("after:one");
        _logger.Exceptions.Should().Equal(failure);
    }

    [Fact]
    public async Task SaveChangesAsync_Should_DispatchEachEventOnce_When_SavedTwice()
    {
        Record("handler");
        using var database = CreateEventDatabase();

        _events.AddEvent(new TestEvent("one"));
        await database.SaveChangesAsync(CurrentCancellationToken);
        await database.SaveChangesAsync(CurrentCancellationToken);

        _handled.Should().Equal("handler:one");
    }

    private void Record(string name) =>
        Handle(@event =>
        {
            _handled.Add($"{name}:{@event.Name}");
            return ValueTask.CompletedTask;
        });

    private void Handle(Func<TestEvent, ValueTask> handle) =>
        _services.AddSingleton<IEventHandler<TestEvent>>(new DelegateEventHandler<TestEvent>(handle));

    private LaneforgeDatabase CreateEventDatabase() =>
        CreateDatabase(_services.BuildServiceProvider(), _logger, _events);
}
