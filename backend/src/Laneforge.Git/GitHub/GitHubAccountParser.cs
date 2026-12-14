namespace Laneforge.Git.GitHub;

internal static class GitHubAccountParser
{
    private const string AccountMarker = " account ";
    private const string AsMarker = " as ";

    public static string? Find(string text)
    {
        foreach (var line in text.AsSpan().EnumerateLines())
        {
            if (!line.Contains("Logged in to", StringComparison.Ordinal))
            {
                continue;
            }

            var marker = line.IndexOf(AccountMarker, StringComparison.Ordinal);
            var length = AccountMarker.Length;
            if (marker < 0)
            {
                marker = line.IndexOf(AsMarker, StringComparison.Ordinal);
                length = AsMarker.Length;
            }

            if (marker < 0)
            {
                continue;
            }

            var rest = line[(marker + length)..];
            var end = rest.IndexOfAny(' ', '(');
            var account = (end < 0 ? rest : rest[..end]).Trim();
            if (!account.IsEmpty)
            {
                return account.ToString();
            }
        }

        return null;
    }
}
