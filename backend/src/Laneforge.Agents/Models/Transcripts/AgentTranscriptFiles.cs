namespace Laneforge.Agents.Models.Transcripts;

public sealed record AgentTranscriptFiles(IReadOnlyList<string> Transcripts, IReadOnlyList<string> Leftovers);
