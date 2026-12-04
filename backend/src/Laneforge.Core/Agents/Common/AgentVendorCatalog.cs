namespace Laneforge.Core.Agents.Common;

[SingletonService]
internal sealed class AgentVendorCatalog
{
    public const string ClaudeCodeStoredName = "claude-code";
    public const string CodexStoredName = "codex";

    private readonly IReadOnlyDictionary<AgentVendor, IAgentVendor> _vendors;

    public AgentVendorCatalog(IEnumerable<IAgentVendor> vendors)
    {
        var items = vendors.ToArray();
        _vendors = items.ToDictionary(vendor => vendor.Vendor);
        if (_vendors.Count != items.Length)
        {
            throw new InvalidOperationException("Each agent vendor must be registered exactly once.");
        }
    }

    public IEnumerable<IAgentVendor> All => _vendors.Values;

    public IAgentVendor? Find(AgentVendor vendor) => _vendors.GetValueOrDefault(vendor);

    public IAgentVendor GetRequired(AgentVendor vendor) =>
        Find(vendor) ?? throw new InvalidOperationException($"Agent vendor {vendor} is not registered.");
}
