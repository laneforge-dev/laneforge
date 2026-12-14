using Laneforge.Git.Models.Transactions;

namespace Laneforge.Testing.Git;

public sealed class FaultingGitJournal : RecordingGitJournal
{
    private int? _failBefore;
    private int? _crashAfter;

    public static FaultingGitJournal FailBeforeEntry(int index) => new() { _failBefore = index };

    public static FaultingGitJournal CrashAfterEntry(int index) => new() { _crashAfter = index };

    public override ValueTask RecordAsync(GitJournalEntry entry, CancellationToken cancellationToken)
    {
        var index = Count;
        if (index == _failBefore)
        {
            throw new SimulatedCrashException($"Journal write {index} failed.");
        }

        Add(entry);
        if (index == _crashAfter)
        {
            throw new SimulatedCrashException($"Crash after journal entry {index}.");
        }

        return ValueTask.CompletedTask;
    }
}
