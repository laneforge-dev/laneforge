using Laneforge.App.Mediator;
using Laneforge.App.UnitTests.Support;
using Laneforge.Testing.Fakes;
using Microsoft.Extensions.Logging;

namespace Laneforge.App.UnitTests.Mediator;

[Collection(MetricsCollection.Name)]
public sealed class ObservabilityBehaviourTests
{
    [Fact]
    public async Task Success_records_ok_and_logs_at_debug()
    {
        using var durations = new MeasurementRecorder<double>("app.handler.duration");
        var logger = new RecordingLogger<ObservabilityBehaviour<TestCommand, int>>();
        var behaviour = new ObservabilityBehaviour<TestCommand, int>(logger, TimeProvider.System);

        await behaviour.Handle(new TestCommand("a", 1), static (_, _) => ValueTask.FromResult(1), TestContext.Current.CancellationToken);

        Outcomes(durations).Should().Equal("ok");
        logger.Levels.Should().Equal(LogLevel.Debug);
    }

    [Fact]
    public async Task Laneforge_exception_records_rejected()
    {
        using var durations = new MeasurementRecorder<double>("app.handler.duration");
        var behaviour = new ObservabilityBehaviour<TestCommand, int>(new RecordingLogger<ObservabilityBehaviour<TestCommand, int>>(), TimeProvider.System);

        var act = async () => await behaviour.Handle(new TestCommand("a", 1), static (_, _) => throw new RejectedTestException(), TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<RejectedTestException>();
        Outcomes(durations).Should().Equal("rejected");
    }

    [Fact]
    public async Task Unknown_exception_records_failed_and_logs_error()
    {
        using var durations = new MeasurementRecorder<double>("app.handler.duration");
        var logger = new RecordingLogger<ObservabilityBehaviour<TestCommand, int>>();
        var behaviour = new ObservabilityBehaviour<TestCommand, int>(logger, TimeProvider.System);

        var act = async () => await behaviour.Handle(new TestCommand("a", 1), static (_, _) => throw new InvalidOperationException("boom"), TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<InvalidOperationException>();
        Outcomes(durations).Should().Equal("failed");
        logger.Levels.Should().Equal(LogLevel.Error);
    }

    private static List<object?> Outcomes(MeasurementRecorder<double> durations) =>
        durations.Measurements
            .Where(measurement => Equals(measurement.Tag("message"), nameof(TestCommand)))
            .Select(measurement => measurement.Tag("outcome"))
            .ToList();
}
