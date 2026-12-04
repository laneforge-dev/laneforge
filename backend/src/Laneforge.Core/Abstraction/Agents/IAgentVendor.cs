namespace Laneforge.Core.Abstraction.Agents;

[RegisterImplementations(RegistrationLifetime.Singleton)]
internal interface IAgentVendor
{
    AgentVendor Vendor { get; }

    string DisplayName { get; }

    string ExecutableName { get; }

    string StoredName { get; }

    Task<IAgentRun> StartAsync(AgentStartRequest request, CancellationToken cancellationToken);
}
