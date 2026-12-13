using Laneforge.Generators;

namespace Laneforge.Core.Store.Models;

[StoreTable("settings")]
internal sealed record Setting
{
    public Setting()
    {
    }

    public Setting(string key, string value)
    {
        Key = key;
        Value = value;
    }

    [StoreKey]
    public string Key { get; set; } = "";

    public string Value { get; set; } = "";
}
