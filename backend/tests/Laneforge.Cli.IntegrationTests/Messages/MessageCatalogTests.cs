using System.Reflection;
using Laneforge.Agents.Exceptions;
using Laneforge.Agents.Texts;
using Laneforge.Cli.Errors;
using Laneforge.Cli.Messages;
using Laneforge.CommandLine.Errors;
using Laneforge.Common.Errors;
using Laneforge.Contracts.Common;
using Laneforge.Git.Exceptions;
using Laneforge.Git.Texts;

namespace Laneforge.Cli.IntegrationTests.Messages;

public sealed class MessageCatalogTests
{
    private static readonly Type[] CodeClasses =
    [
        typeof(ErrorCodes),
        typeof(TextCodes),
        typeof(CliErrorCodes),
        typeof(CommandLineErrorCodes),
        typeof(CommonErrorCodes),
        typeof(AgentsErrorCodes),
        typeof(AgentsTextCodes),
        typeof(GitErrorCodes),
        typeof(GitTextCodes)
    ];

    private static readonly string[] Sample = ["agent", "branch", "count", "detail", "path", "period", "reason", "value"];

    [Fact]
    public void Every_backend_code_has_a_message()
    {
        MessageCatalog.Messages.Keys.Should().Contain(Codes());
    }

    [Fact]
    public void Every_message_has_a_backend_code()
    {
        Codes().Should().Contain(MessageCatalog.Messages.Keys);
    }

    [Fact]
    public void Every_message_formats_with_sample_values()
    {
        foreach (var (code, pattern) in MessageCatalog.Messages)
        {
            var values = Placeholders(pattern).ToDictionary(name => name, SampleFor, StringComparer.Ordinal);
            var act = () => IcuFormatter.Format(pattern, values);
            act.Should().NotThrow($"the message for {code} must format");
        }
    }

    [Fact]
    public void Translate_uses_the_message_for_a_known_code()
    {
        var text = MessageCatalog.Translate(TextCodes.ValidationPeriodTooLong, "fallback", new ErrorValues { { "maximum", 31 } });

        text.Should().Contain("31").And.NotBe("fallback");
    }

    [Fact]
    public void Translate_falls_back_to_the_text_for_an_unknown_code()
    {
        MessageCatalog.Translate("Unknown.Code", "fallback", ErrorValues.Empty).Should().Be("fallback");
        MessageCatalog.Translate(null, "fallback", ErrorValues.Empty).Should().Be("fallback");
    }

    [Fact]
    public void Translate_falls_back_to_the_text_when_a_value_is_missing()
    {
        MessageCatalog.Translate(TextCodes.ReadinessSignInExpiresSoon, "fallback", ErrorValues.Empty).Should().Be("fallback");
    }

    private static string[] Codes() =>
        [.. CodeClasses.SelectMany(type => type
            .GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)
            .Where(field => field.IsLiteral)
            .Select(field => (string)field.GetRawConstantValue()!)).Distinct()];

    private static IEnumerable<string> Placeholders(string pattern)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        for (var index = 0; index < pattern.Length; index++)
        {
            if (pattern[index] != '{')
            {
                continue;
            }

            var end = pattern.IndexOfAny([',', '}'], index);
            if (end > index + 1)
            {
                names.Add(pattern[(index + 1)..end].Trim());
            }
        }

        return names.Where(name => name.Length > 0 && char.IsLetter(name[0]) && !name.Contains(' '));
    }

    private static string SampleFor(string name) => name switch
    {
        "expiresAt" => "2030-01-05T10:00:00Z",
        "count" or "minimum" or "maximum" or "start" or "end" or "number" or "limitUsd" => "3",
        "period" => "day",
        "reason" => "other",
        _ => "sample"
    };
}
