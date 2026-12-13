using System.ComponentModel.DataAnnotations;

namespace Laneforge.Core.Store.Options;

internal sealed class StoreOptions
{
    public const string Section = nameof(StoreOptions);

    [Required]
    public string DatabasePath { get; set; } = System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        ".laneforge",
        "laneforge.db");
}
