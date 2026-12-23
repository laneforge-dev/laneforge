using System.Diagnostics;
using Laneforge.Common.Processes.Ownership;
using Laneforge.Testing.Agents;
using Laneforge.Testing.Async;
using Laneforge.Testing.Files;

namespace Laneforge.Common.UnitTests.Processes;

public sealed class ProcessLedgerTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "laneforge-tests", "ledger-" + Guid.NewGuid().ToString("N"));
    private readonly List<Process> _started = [];

    public ProcessLedgerTests() => Directory.CreateDirectory(_folder);

    [Fact]
    public async Task End_stops_recorded_processes_and_leaves_others_alone()
    {
        var recorded = Start();
        var other = Start();
        var ledger = ProcessLedger.For(_folder, ProcessIdentity.Of(System.Environment.ProcessId)!.Value);
        ledger.Add(ProcessIdentity.Of(recorded.Id)!.Value);

        await ledger.EndAsync(TimeSpan.Zero);

        recorded.WaitForExit(TestTimeouts.Default).Should().BeTrue();
        other.HasExited.Should().BeFalse();
        File.Exists(ledger.FilePath).Should().BeFalse();
    }

    [Fact]
    public async Task End_leaves_a_process_with_a_reused_id_alone()
    {
        var reused = Start();
        var identity = ProcessIdentity.Of(reused.Id)!.Value;
        var ledger = ProcessLedger.For(_folder, identity);
        ledger.Add(identity with { StartedAt = identity.StartedAt - 1 });

        await ledger.EndAsync(TimeSpan.Zero);

        reused.HasExited.Should().BeFalse();
    }

    [Fact]
    public void Only_ledgers_of_ended_hosts_are_abandoned()
    {
        var host = ProcessIdentity.Of(System.Environment.ProcessId)!.Value;
        var ended = ProcessLedger.For(_folder, host with { StartedAt = host.StartedAt - 1 });
        ProcessLedger.For(_folder, host).Add(host);
        ended.Add(host);

        ProcessLedger.Abandoned(_folder).Should().ContainSingle().Which.FilePath.Should().Be(ended.FilePath);
    }

    public void Dispose()
    {
        foreach (var process in _started)
        {
            if (!process.HasExited)
            {
                process.Kill();
                process.WaitForExit();
            }

            process.Dispose();
        }

        TestDirectory.Delete(_folder);
    }

    private Process Start()
    {
        var process = FakeAgentExecutables.StartSleeping();
        _started.Add(process);
        return process;
    }
}
