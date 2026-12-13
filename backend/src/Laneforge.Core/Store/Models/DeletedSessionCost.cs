using Laneforge.Generators;

namespace Laneforge.Core.Store.Models;

[StoreTable("deleted_session_costs")]
[StoreForeignKey(nameof(RepositoryId), typeof(StoredRepository), OnDelete = StoreDelete.SetNull)]
internal sealed record DeletedSessionCost
{
    public DeletedSessionCost()
    {
    }

    public DeletedSessionCost(Guid id, Guid? repositoryId, AgentVendor vendor, string? title, string cwd, DateTimeOffset createdAt, DateTimeOffset deletedAt)
    {
        Id = id;
        RepositoryId = repositoryId;
        Vendor = vendor;
        Title = title;
        Cwd = cwd;
        CreatedAt = createdAt;
        DeletedAt = deletedAt;
    }

    [StoreKey]
    public Guid Id { get; set; }

    public Guid? RepositoryId { get; set; }

    public AgentVendor Vendor { get; set; }

    public string? Title { get; set; }

    public string Cwd { get; set; } = "";

    public DateTimeOffset CreatedAt { get; set => field = value.ToUniversalTime(); }

    public DateTimeOffset DeletedAt { get; set => field = value.ToUniversalTime(); }
}
