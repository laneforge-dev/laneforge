using System.Text.Json;

namespace Laneforge.Git.Transactions;

internal static class GitJournalEntries
{
    public static GitJournalEntry Create(GitCommand command, GitJournalPhase phase, GitJournalPayload payload) =>
        new(command, phase, JsonSerializer.Serialize(payload, GitJournalJsonContext.Default.GitJournalPayload));

    public static T Read<T>(GitJournalEntry entry) where T : GitJournalPayload =>
        JsonSerializer.Deserialize(entry.Payload, GitJournalJsonContext.Default.GitJournalPayload) as T
        ?? throw new InvalidOperationException($"Journal entry for git {entry.Command.ToText()} does not hold a {typeof(T).Name} payload.");
}
