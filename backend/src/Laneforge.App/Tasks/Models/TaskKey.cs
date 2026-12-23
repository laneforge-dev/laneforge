using System.Globalization;

namespace Laneforge.App.Tasks.Models;

internal readonly record struct TaskKey(string Prefix, int Number)
{
    public static string? Compose(string? prefix, int number) =>
        string.IsNullOrEmpty(prefix) ? null : new TaskKey(prefix, number).ToString();

    public override string ToString() => string.Create(CultureInfo.InvariantCulture, $"{Prefix}-{Number}");
}
