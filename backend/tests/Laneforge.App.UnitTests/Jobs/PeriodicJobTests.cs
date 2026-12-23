using Laneforge.App.Jobs;
using Laneforge.App.Startup;
using Laneforge.Testing.Async;
using Laneforge.Testing.Fakes;
using Laneforge.Testing.Time;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Laneforge.App.UnitTests.Jobs;

public sealed class PeriodicJobTests : IAsyncLifetime
{
    private readonly TimerSignalingTimeProvider _time = new();
    private readonly JobRunLog _log = new();
    private readonly RecordingLogger<CountingJob> _logger = new();
    private ServiceProvider _services = null!;
    private CountingJob _job = null!;

    public ValueTask InitializeAsync()
    {
        _services = new ServiceCollection()
            .AddSingleton(_log)
            .AddSingleton<AppStartupGate>()
            .AddSingleton<JobGate>()
            .AddSingleton<JobTrigger<CountingJobService>>()
            .AddScoped<CountingJobService>()
            .BuildServiceProvider();
        _job = new CountingJob(
            _services.GetRequiredService<IServiceScopeFactory>(),
            Trigger,
            Gate,
            _time,
            _logger);
        return ValueTask.CompletedTask;
    }

    public async ValueTask DisposeAsync()
    {
        await _job.StopAsync(TestContext.Current.CancellationToken);
        _job.Dispose();
        await _services.DisposeAsync();
    }

    private AppStartupGate Gate => _services.GetRequiredService<AppStartupGate>();

    private JobTrigger<CountingJobService> Trigger => _services.GetRequiredService<JobTrigger<CountingJobService>>();

    [Fact]
    public async Task Waits_for_the_gate_then_runs_on_start()
    {
        await _job.StartAsync(TestContext.Current.CancellationToken);
        await Task.Delay(50, TestContext.Current.CancellationToken);
        _log.Runs.Should().Be(0);

        Gate.Open();

        await Eventually.UntilAsync(() => _log.Runs == 1, cancellationToken: TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task Runs_again_after_the_interval()
    {
        Gate.Open();
        await _job.StartAsync(TestContext.Current.CancellationToken);
        await Eventually.UntilAsync(() => _log.Runs == 1, cancellationToken: TestContext.Current.CancellationToken);
        await _time.TimerCreated;

        _time.Advance(CountingJob.Every);

        await Eventually.UntilAsync(() => _log.Runs == 2, cancellationToken: TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task Request_runs_early_and_coalesces()
    {
        Gate.Open();
        await _job.StartAsync(TestContext.Current.CancellationToken);
        await Eventually.UntilAsync(() => _log.Runs == 1, cancellationToken: TestContext.Current.CancellationToken);
        await _time.TimerCreated;

        Trigger.Request();
        Trigger.Request();

        await Eventually.UntilAsync(() => _log.Runs == 2, cancellationToken: TestContext.Current.CancellationToken);
        await Task.Delay(100, TestContext.Current.CancellationToken);
        _log.Runs.Should().Be(2);
    }

    [Fact]
    public async Task Failure_is_logged_and_the_loop_continues()
    {
        _log.FailNext(1);
        Gate.Open();
        await _job.StartAsync(TestContext.Current.CancellationToken);
        await Eventually.UntilAsync(() => _log.Runs == 1, cancellationToken: TestContext.Current.CancellationToken);

        Trigger.Request();

        await Eventually.UntilAsync(() => _log.Runs == 2, cancellationToken: TestContext.Current.CancellationToken);
        _logger.Levels.Should().Contain(LogLevel.Error);
    }

    [Fact]
    public async Task Each_run_gets_its_own_scope()
    {
        Gate.Open();
        await _job.StartAsync(TestContext.Current.CancellationToken);
        await Eventually.UntilAsync(() => _log.Runs == 1, cancellationToken: TestContext.Current.CancellationToken);

        Trigger.Request();
        await Eventually.UntilAsync(() => _log.Runs == 2, cancellationToken: TestContext.Current.CancellationToken);

        _log.Services[0].Should().NotBeSameAs(_log.Services[1]);
    }
}
