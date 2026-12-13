using Laneforge.Generators;

namespace Laneforge.Core.Store.Models;

[StoreTable("repositories")]
[StoreIndex(nameof(Path), IsUnique = true)]
internal sealed record StoredRepository
{
    public StoredRepository()
    {
    }

    public StoredRepository(Guid id, string path, string name, string baseBranch, DateTimeOffset registeredAt)
    {
        Id = id;
        Path = path;
        Name = name;
        BaseBranch = baseBranch;
        RegisteredAt = registeredAt;
    }

    [StoreKey]
    public Guid Id { get; set; }

    public string Path { get; set; } = "";

    public string Name { get; set; } = "";

    public string BaseBranch { get; set; } = "";

    public DateTimeOffset RegisteredAt { get; set => field = value.ToUniversalTime(); }
}
