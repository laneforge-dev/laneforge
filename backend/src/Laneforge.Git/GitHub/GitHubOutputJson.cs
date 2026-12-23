using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace Laneforge.Git.GitHub;

internal static class GitHubOutputJson
{
    public static T? Read<T>(GhCommand command, GitOutput output, JsonTypeInfo<T> type)
    {
        try
        {
            return JsonSerializer.Deserialize(output.Span, type);
        }
        catch (JsonException exception)
        {
            throw new GitHubCommandException(command, output.ExitCode, $"Unexpected gh output: {exception.Message}");
        }
    }
}
