namespace Laneforge.Core.Agents.Transcripts.Models;

internal sealed record AgentTranscriptFiles(IReadOnlyList<string> Transcripts, IReadOnlyList<string> Leftovers);
