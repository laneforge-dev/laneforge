namespace Laneforge.Core.Store.Models;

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

    public string Key { get; set; } = "";

    public string Value { get; set; } = "";
}
