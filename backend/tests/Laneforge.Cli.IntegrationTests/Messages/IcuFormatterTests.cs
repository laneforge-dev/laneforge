using Laneforge.Cli.Messages;

namespace Laneforge.Cli.IntegrationTests.Messages;

public sealed class IcuFormatterTests
{
    [Theory]
    [InlineData("Hello {name}.", "Hello Ada.")]
    [InlineData("It''s {name}", "It's Ada")]
    [InlineData("Quoted '{'name'}'", "Quoted {name}")]
    [InlineData("{count, plural, one {# file} other {# files}}", "3 files")]
    [InlineData("{kind, select, a {Alpha} other {Other {name}}}", "Other Ada")]
    [InlineData("{amount, number, ::.00} USD", "12.50 USD")]
    [InlineData("{big, number}", "12,345")]
    [InlineData("{when, date, medium}", "Jan 5, 2030")]
    public void Format_renders_the_supported_subset(string pattern, string expected)
    {
        var values = new ErrorValues
        {
            { "name", "Ada" },
            { "count", "3" },
            { "kind", "z" },
            { "amount", "12.5" },
            { "big", "12345" },
            { "when", "2030-01-05T10:00:00Z" }
        };

        IcuFormatter.Format(pattern, values).Should().Be(expected);
    }

    [Fact]
    public void Plural_picks_one_for_a_single_item_and_exact_matches_first()
    {
        const string pattern = "{count, plural, =0 {none} one {# file} other {# files}}";

        IcuFormatter.Format(pattern, new ErrorValues { { "count", "1" } }).Should().Be("1 file");
        IcuFormatter.Format(pattern, new ErrorValues { { "count", "0" } }).Should().Be("none");
    }

    [Fact]
    public void Missing_value_throws_a_format_exception()
    {
        var act = () => IcuFormatter.Format("Hello {name}", ErrorValues.Empty);

        act.Should().Throw<FormatException>();
    }

    [Fact]
    public void Unsupported_argument_type_throws_a_format_exception()
    {
        var act = () => IcuFormatter.Format("{name, time}", new ErrorValues { { "name", "x" } });

        act.Should().Throw<FormatException>();
    }
}
