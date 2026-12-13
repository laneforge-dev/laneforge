using Laneforge.Generators;

namespace Laneforge.Core.Store.Models;

[StoreTable("deleted_sessions")]
[StoreIndex(nameof(Vendor), nameof(ExternalSessionId), IsUnique = true)]
internal sealed record DeletedSession
{
    public DeletedSession()
    {
    }

    public DeletedSession(Guid id, AgentVendor vendor, string externalSessionId, DateTimeOffset deletedAt)
    {
        Id = id;
        Vendor = vendor;
        ExternalSessionId = externalSessionId;
        DeletedAt = deletedAt;
    }

    [StoreKey]
    public Guid Id { get; set; }

    public AgentVendor Vendor { get; set; }

    public string ExternalSessionId { get; set; } = "";

    public DateTimeOffset DeletedAt { get; set => field = value.ToUniversalTime(); }
}
