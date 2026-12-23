using Laneforge.Agents.Claude;
using Laneforge.Agents.Common.Sessions;

namespace Laneforge.Agents.UnitTests.Sessions;

public sealed class SessionEndTests
{
    [Fact]
    public void Clean_exit_stops_the_session_without_an_error() =>
        End(AgentExit.Exited(0, ""), resumeFailed: true).Should().Equal(new StatusChanged(AgentStatus.Stopped, "s1", null));

    [Fact]
    public void Crash_before_the_resumed_session_starts_reports_a_failed_resume()
    {
        var events = End(AgentExit.Exited(1, " no conversation \n"), resumeFailed: true);

        events.OfType<ErrorRaised>().Should().ContainSingle().Which.Should().Be(new ErrorRaised(AgentsErrorCodes.ResumeFailed, "no conversation"));
        events[^1].Should().Be(new StatusChanged(AgentStatus.Failed, "s1", null));
    }

    [Fact]
    public void Crash_of_a_running_session_reports_the_exited_process() =>
        End(AgentExit.Exited(1, ""), resumeFailed: false).OfType<ErrorRaised>().Should().ContainSingle().Which.Code.Should().Be(AgentsErrorCodes.ProcessExited);

    [Fact]
    public void Lost_connection_of_a_running_session_reports_the_closed_connection() =>
        End(AgentExit.Lost("gone"), resumeFailed: false).OfType<ErrorRaised>().Should().ContainSingle().Which.Code.Should().Be(AgentsErrorCodes.ConnectionClosed);

    private static List<AgentEvent> End(AgentExit exit, bool resumeFailed)
    {
        var events = new List<AgentEvent>();
        SessionEnd.From(exit, stopRequested: false, "s1", ClaudeAgent.Definition, resumeFailed, events);
        return events;
    }
}
