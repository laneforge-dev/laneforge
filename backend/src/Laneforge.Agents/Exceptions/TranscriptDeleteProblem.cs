namespace Laneforge.Agents.Exceptions;

[EnumText]
public enum TranscriptDeleteProblem
{
    [Text("session-open")] SessionOpen,
    [Text("file-locked")] FileLocked
}
