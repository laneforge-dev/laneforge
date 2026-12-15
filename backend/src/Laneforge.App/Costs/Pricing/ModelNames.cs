using System.Text.RegularExpressions;

namespace Laneforge.App.Costs.Pricing;

internal static partial class ModelNames
{
    public static string? Normalize(string? model)
    {
        if (string.IsNullOrWhiteSpace(model))
        {
            return null;
        }

        var name = model.Trim().ToLowerInvariant();
        name = BracketSuffix().Replace(name, string.Empty);
        if (name.LastIndexOf('/') is var slash and >= 0)
        {
            name = name[(slash + 1)..];
        }

        if (name.IndexOf('@') is var at and > 0)
        {
            name = name[..at];
        }

        name = BedrockPrefix().Replace(name, string.Empty);
        name = BedrockSuffix().Replace(name, string.Empty);
        name = DateSuffix().Replace(name, string.Empty);
        if (name.StartsWith("claude-", StringComparison.Ordinal))
        {
            name = name.Replace('.', '-');
        }

        return name.Length == 0 ? null : name;
    }

    [GeneratedRegex(@"\[[^\]]*\]$")]
    private static partial Regex BracketSuffix();

    [GeneratedRegex(@"^([a-z]{2,4}\.)?anthropic\.")]
    private static partial Regex BedrockPrefix();

    [GeneratedRegex(@"-v\d+(:\d+)?$")]
    private static partial Regex BedrockSuffix();

    [GeneratedRegex(@"-(?:\d{8}|\d{4}-\d{2}-\d{2})$")]
    private static partial Regex DateSuffix();
}
