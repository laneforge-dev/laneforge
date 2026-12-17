namespace Laneforge.Git.Models.Transactions;

[EnumText]
public enum GitJournalPhase
{
    [Text("undo")] Undo,
    [Text("finalize")] Finalize
}
