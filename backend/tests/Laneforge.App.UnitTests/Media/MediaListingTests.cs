using Laneforge.Agents.Models.Events;
using Laneforge.App.Media;
using Laneforge.App.Media.Models;
using Laneforge.Contracts.Media.Models;

namespace Laneforge.App.UnitTests.Media;

public sealed class MediaListingTests
{
    [Fact]
    public void Pages_run_newest_first()
    {
        var media = Files(5);

        var first = MediaListing.Page(media, new MediaQuery(Limit: 2));
        var second = MediaListing.Page(media, new MediaQuery(Before: first.NextCursor, Limit: 2));
        var third = MediaListing.Page(media, new MediaQuery(Before: second.NextCursor, Limit: 2));

        first.Items.Select(item => item.EventSequence).Should().Equal(5, 4);
        second.Items.Select(item => item.EventSequence).Should().Equal(3, 2);
        third.Items.Select(item => item.EventSequence).Should().Equal(1);
        third.NextCursor.Should().BeNull();
        new[] { first.Total, second.Total, third.Total }.Should().AllBeEquivalentTo(5);
    }

    [Fact]
    public void Rows_of_one_event_are_ordered_by_id_across_pages()
    {
        List<SessionMediaRecord> media = [Row(1, "a"), Row(1, "b"), Row(1, "c")];

        var first = MediaListing.Page(media, new MediaQuery(Limit: 2));
        var second = MediaListing.Page(media, new MediaQuery(Before: first.NextCursor, Limit: 2));

        first.Items.Concat(second.Items).Select(item => item.Id).Should().Equal(media.Select(item => item.Id).Order());
    }

    [Fact]
    public void Limit_below_one_returns_one_item() =>
        MediaListing.Page(Files(3), new MediaQuery(Limit: 0)).Items.Should().ContainSingle();

    [Fact]
    public void Unknown_cursor_position_returns_nothing_after_the_oldest()
    {
        var media = Files(2);

        var page = MediaListing.Page(media, new MediaQuery(Before: new MediaCursor(0, Guid.Empty).Format()));

        page.Items.Should().BeEmpty();
        page.Total.Should().Be(2);
    }

    [Fact]
    public void Kind_and_sources_filter()
    {
        List<SessionMediaRecord> media =
        [
            Row(1, "shot.png", AgentMediaKindContract.Image, AgentMediaSources.Tool),
            Row(2, "w.txt", AgentMediaKindContract.File, AgentMediaSources.Written),
            Row(3, "m.txt", AgentMediaKindContract.File, AgentMediaSources.Mentioned)
        ];

        var images = MediaListing.Page(media, new MediaQuery(Kind: AgentMediaKindContract.Image));
        var outputs = MediaListing.Page(media, new MediaQuery(Sources: AgentMediaSources.Written | AgentMediaSources.Generated));
        var mentionedFiles = MediaListing.Page(media, new MediaQuery(Kind: AgentMediaKindContract.File, Sources: AgentMediaSources.Mentioned));

        images.Items.Select(item => item.Name).Should().Equal("shot.png");
        outputs.Items.Select(item => item.Name).Should().Equal("w.txt");
        mentionedFiles.Items.Select(item => item.Name).Should().Equal("m.txt");
        mentionedFiles.Total.Should().Be(1);
    }

    [Fact]
    public void Search_matches_name_and_path_ignoring_case()
    {
        List<SessionMediaRecord> media =
        [
            Row(1, "q1.csv", path: "/work/Reports/q1.csv"),
            Row(2, "Summary.md", path: "/work/Summary.md"),
            Row(3, "other.txt", path: "/work/other.txt")
        ];

        MediaListing.Page(media, new MediaQuery(Search: " reports ")).Items.Select(item => item.Name).Should().Equal("q1.csv");
        MediaListing.Page(media, new MediaQuery(Search: "SUMMARY")).Items.Select(item => item.Name).Should().Equal("Summary.md");
        MediaListing.Page(media, new MediaQuery(Search: "")).Total.Should().Be(3);
    }

    [Fact]
    public void Around_returns_the_page_that_contains_the_item()
    {
        var media = Files(7);

        var withinFirstPage = MediaListing.Page(media, new MediaQuery(Around: media[5].Id, Limit: 3));
        var deeper = MediaListing.Page(media, new MediaQuery(Around: media[1].Id, Limit: 3));
        var next = MediaListing.Page(media, new MediaQuery(Before: deeper.NextCursor, Limit: 3));
        var unknown = MediaListing.Page(media, new MediaQuery(Around: Guid.NewGuid(), Limit: 3));

        withinFirstPage.Items.Select(item => item.EventSequence).Should().Equal(7, 6, 5);
        deeper.Items.Select(item => item.EventSequence).Should().Equal(7, 6, 5, 4, 3, 2);
        deeper.Total.Should().Be(7);
        next.Items.Select(item => item.EventSequence).Should().Equal(1);
        unknown.Items.Select(item => item.EventSequence).Should().Equal(7, 6, 5);
    }

    private static List<SessionMediaRecord> Files(int count)
    {
        List<SessionMediaRecord> media = [];
        for (var sequence = 1; sequence <= count; sequence++)
        {
            media.Add(Row(sequence, $"file-{sequence}.txt"));
        }

        return media;
    }

    private static SessionMediaRecord Row(
        long sequence,
        string name,
        AgentMediaKindContract kind = AgentMediaKindContract.File,
        AgentMediaSources sources = AgentMediaSources.Written,
        string? path = null) => new()
    {
        Id = Guid.NewGuid(),
        SessionId = Guid.Empty,
        Kind = kind,
        Sources = (int)sources,
        Name = name,
        MediaType = "text/plain",
        Path = path ?? "/work/" + name,
        EventSequence = sequence
    };
}
