using Laneforge.Core.Agents.Transcripts.Models;

namespace Laneforge.Core.Abstraction.Agents;

[RegisterImplementations(RegistrationLifetime.Singleton)]
internal interface IAgentTranscriptStore
{
    AgentVendor Vendor { get; }

    AgentTranscriptFiles Find(string? externalSessionId, IReadOnlyList<string> knownTranscripts);

    Task DeleteAsync(string? externalSessionId, AgentTranscriptFiles files, bool includeLeftovers, CancellationToken cancellationToken);
}
