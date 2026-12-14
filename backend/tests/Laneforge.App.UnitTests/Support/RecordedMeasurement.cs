namespace Laneforge.App.UnitTests.Support;

public sealed record RecordedMeasurement<T>(T Value, KeyValuePair<string, object?>[] Tags)
    where T : struct
{
    public object? Tag(string key) => Tags.FirstOrDefault(tag => tag.Key == key).Value;
}
