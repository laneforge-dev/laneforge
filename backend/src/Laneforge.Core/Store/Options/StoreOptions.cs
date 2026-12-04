namespace Laneforge.Core.Store.Options;

[Option]
internal sealed class StoreOptions
{
    public string DatabasePath { get; set; } = System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        ".laneforge",
        "laneforge.db");
}
