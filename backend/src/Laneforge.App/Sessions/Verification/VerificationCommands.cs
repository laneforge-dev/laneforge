using System.Text;
using System.Text.Json;
using Laneforge.Agents.Models.Events;

namespace Laneforge.App.Sessions.Verification;

internal static class VerificationCommands
{
    public const int MaximumCommandLength = 500;

    private static readonly string[] Separators = ["&&", "||", ";", "|", "\n"];
    private static readonly HashSet<string> Prefixes = new(StringComparer.Ordinal) { "rtk", "bypass", "time", "npx", "uv", "poetry", "exec", "sudo", "env" };
    private static readonly HashSet<string> PackageManagers = new(StringComparer.Ordinal) { "pnpm", "npm", "yarn", "bun" };
    private static readonly HashSet<string> Scripts = new(StringComparer.Ordinal) { "test", "build", "typecheck", "lint", "check", "verify", "e2e" };

    private static readonly Dictionary<string, HashSet<string>> Subcommands = new(StringComparer.Ordinal)
    {
        ["dotnet"] = ["test", "build"],
        ["cargo"] = ["test", "check", "build", "clippy", "nextest"],
        ["go"] = ["test", "build", "vet"],
        ["make"] = ["test", "check", "build"],
        ["gradle"] = ["test", "build", "check"],
        ["./gradlew"] = ["test", "build", "check"],
        ["mvn"] = ["test", "verify", "package"],
        ["swift"] = ["test", "build"],
        ["xcodebuild"] = ["test", "build"],
        ["playwright"] = ["test"]
    };

    private static readonly HashSet<string> StandaloneTools = new(StringComparer.Ordinal) { "pytest", "vitest", "jest", "tsc" };

    public static string? Find(AgentToolCall call)
    {
        if (call.Category != AgentToolCategory.Command || CommandOf(call.Input) is not { Length: > 0 } command)
        {
            return null;
        }

        return IsVerification(command) ? Display(command) : null;
    }

    public static string? CommandOf(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return null;
        }

        if (!input.AsSpan().TrimStart().StartsWith("{", StringComparison.Ordinal))
        {
            return input;
        }

        var bytes = Encoding.UTF8.GetBytes(input);
        var reader = new Utf8JsonReader(bytes);
        try
        {
            if (!reader.Read() || reader.TokenType != JsonTokenType.StartObject)
            {
                return input;
            }

            while (reader.Read())
            {
                if (reader.TokenType == JsonTokenType.EndObject && reader.CurrentDepth == 0)
                {
                    return null;
                }

                if (reader.TokenType == JsonTokenType.PropertyName && reader.CurrentDepth == 1)
                {
                    var isCommand = reader.ValueTextEquals("command"u8) || reader.ValueTextEquals("cmd"u8);
                    reader.Read();
                    if (isCommand && reader.TokenType == JsonTokenType.String)
                    {
                        return reader.GetString();
                    }

                    reader.Skip();
                }
            }
        }
        catch (JsonException)
        {
            return null;
        }

        return null;
    }

    public static bool IsVerification(string command)
    {
        foreach (var segment in command.Split(Separators, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (IsVerificationSegment(segment))
            {
                return true;
            }
        }

        return false;
    }

    public static string Display(string command)
    {
        var trimmed = command.Trim();
        return trimmed.Length <= MaximumCommandLength ? trimmed : trimmed[..MaximumCommandLength];
    }

    private static bool IsVerificationSegment(string segment)
    {
        var tokens = segment.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .SkipWhile(token => Prefixes.Contains(token) || token.Contains('=', StringComparison.Ordinal))
            .ToArray();
        if (tokens.Length == 0)
        {
            return false;
        }

        var tool = tokens[0].StartsWith("./", StringComparison.Ordinal) ? tokens[0] : Path.GetFileName(tokens[0]);
        var arguments = tokens.Skip(1).Where(token => !token.StartsWith('-')).ToArray();

        if (StandaloneTools.Contains(tool))
        {
            return true;
        }

        if (tool is "python" or "python3")
        {
            return tokens.Contains("pytest", StringComparer.Ordinal);
        }

        if (PackageManagers.Contains(tool))
        {
            return arguments.Any(argument => Scripts.Contains(argument.Split(':')[0]));
        }

        return Subcommands.TryGetValue(tool, out var subcommands)
               && arguments.FirstOrDefault() is { } subcommand
               && subcommands.Contains(subcommand);
    }
}
