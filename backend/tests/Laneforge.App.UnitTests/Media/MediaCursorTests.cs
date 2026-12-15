using Laneforge.App.Media;
using Laneforge.App.Media.Models;

namespace Laneforge.App.UnitTests.Media;

public sealed class MediaCursorTests
{
    private static readonly Guid Id = Guid.Parse("00000000-0000-0000-0000-000000000005");

    [Fact]
    public void Cursor_round_trips()
    {
        var cursor = new MediaCursor(42, Id);

        var text = cursor.Format();

        text.Should().Be("42_00000000000000000000000000000005");
        MediaCursor.TryParse(text, out var parsed).Should().BeTrue();
        parsed.Should().Be(cursor);
    }

    [Fact]
    public void Cursor_is_taken_from_a_media_row() =>
        MediaCursor.From(new SessionMediaRecord { Id = Id, EventSequence = 7 }).Should().Be(new MediaCursor(7, Id));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("42")]
    [InlineData("_00000000000000000000000000000005")]
    [InlineData("-1_00000000000000000000000000000005")]
    [InlineData("x_00000000000000000000000000000005")]
    [InlineData("42_not-a-guid")]
    [InlineData("42_00000000-0000-0000-0000-000000000005")]
    [InlineData("42_00000000000000000000000000000005_1")]
    public void Malformed_cursor_is_rejected(string? value)
    {
        MediaCursor.TryParse(value, out var cursor).Should().BeFalse();
        cursor.Should().Be(default(MediaCursor));
    }

    [Theory]
    [InlineData(41, "00000000-0000-0000-0000-000000000001", true)]
    [InlineData(42, "00000000-0000-0000-0000-000000000009", true)]
    [InlineData(42, "00000000-0000-0000-0000-000000000005", false)]
    [InlineData(42, "00000000-0000-0000-0000-000000000001", false)]
    [InlineData(43, "00000000-0000-0000-0000-000000000009", false)]
    public void Cursor_precedes_older_rows_and_later_ids_of_the_same_event(long sequence, string id, bool expected) =>
        new MediaCursor(42, Id).Precedes(new SessionMediaRecord { EventSequence = sequence, Id = Guid.Parse(id) }).Should().Be(expected);
}
