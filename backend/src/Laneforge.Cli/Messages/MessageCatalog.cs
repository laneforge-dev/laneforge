using System.Reflection;

namespace Laneforge.Cli.Messages;

internal static class MessageCatalog
{
    private const string ResourcePrefix = "locales/en/";

    private static readonly Lazy<IReadOnlyDictionary<string, string>> Loaded = new(Load);

    public static IReadOnlyDictionary<string, string> Messages => Loaded.Value;

    public static string Translate(string? code, string text, IReadOnlyDictionary<string, string> values)
    {
        if (code is null || !Messages.TryGetValue(code, out var pattern))
        {
            return text;
        }

        try
        {
            return IcuFormatter.Format(pattern, values);
        }
        catch (FormatException)
        {
            return text;
        }
    }

    private static Dictionary<string, string> Load()
    {
        var assembly = typeof(MessageCatalog).Assembly;
        var messages = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var name in assembly.GetManifestResourceNames().Where(name => name.StartsWith(ResourcePrefix, StringComparison.Ordinal)))
        {
            using var stream = assembly.GetManifestResourceStream(name)!;
            var file = JsonSerializer.Deserialize(stream, MessageJsonContext.Default.DictionaryStringString)!;
            foreach (var (code, pattern) in file)
            {
                messages[code] = pattern;
            }
        }

        return messages;
    }
}
