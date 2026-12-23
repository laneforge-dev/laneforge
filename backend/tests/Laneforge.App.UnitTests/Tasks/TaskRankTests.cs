using Laneforge.App.Tasks.Models;

namespace Laneforge.App.UnitTests.Tasks;

public sealed class TaskRankTests
{
    [Fact]
    public void First_is_in_the_middle_of_the_digit_range()
    {
        TaskRank.First().Value.Should().Be("V");
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData(null, "V")]
    [InlineData("V", null)]
    [InlineData("A", "B")]
    [InlineData("A", "A1")]
    [InlineData("z", null)]
    [InlineData(null, "1")]
    [InlineData(null, "01")]
    [InlineData("Az", "B")]
    [InlineData("A0001", "A0002")]
    public void Between_sorts_strictly_between_its_neighbours(string? before, string? after)
    {
        var rank = TaskRank.Between(before, after).Value;

        if (before is not null)
        {
            string.CompareOrdinal(before, rank).Should().BeNegative();
        }

        if (after is not null)
        {
            string.CompareOrdinal(rank, after).Should().BeNegative();
        }

        rank.Should().NotEndWith("0");
    }

    [Theory]
    [InlineData("B", "A")]
    [InlineData("A", "A")]
    [InlineData("A0", null)]
    [InlineData("A-", null)]
    public void Between_rejects_invalid_neighbours(string before, string? after)
    {
        var act = () => TaskRank.Between(before, after);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Many_inserts_at_the_top_keep_the_order()
    {
        var ranks = new List<string> { TaskRank.First().Value };
        for (var index = 0; index < 500; index++)
        {
            ranks.Insert(0, TaskRank.Between(null, ranks[0]).Value);
        }

        ranks.Should().BeInAscendingOrder(StringComparer.Ordinal).And.OnlyHaveUniqueItems();
    }

    [Fact]
    public void Many_inserts_at_the_bottom_keep_the_order()
    {
        var ranks = new List<string> { TaskRank.First().Value };
        for (var index = 0; index < 500; index++)
        {
            ranks.Add(TaskRank.Between(ranks[^1], null).Value);
        }

        ranks.Should().BeInAscendingOrder(StringComparer.Ordinal).And.OnlyHaveUniqueItems();
    }

    [Fact]
    public void Many_random_inserts_keep_the_order()
    {
        var random = new Random(131);
        var ranks = new List<string>();
        for (var index = 0; index < 2000; index++)
        {
            var position = random.Next(ranks.Count + 1);
            var before = position > 0 ? ranks[position - 1] : null;
            var after = position < ranks.Count ? ranks[position] : null;
            ranks.Insert(position, TaskRank.Between(before, after).Value);
        }

        ranks.Should().BeInAscendingOrder(StringComparer.Ordinal).And.OnlyHaveUniqueItems();
    }

    [Fact]
    public void Repeated_inserts_between_the_same_neighbours_converge_without_collisions()
    {
        var low = "A";
        var high = "B";
        var seen = new HashSet<string>();
        for (var index = 0; index < 300; index++)
        {
            var middle = TaskRank.Between(low, high).Value;
            seen.Add(middle).Should().BeTrue();
            high = middle;
        }

        string.CompareOrdinal(low, high).Should().BeNegative();
    }

    [Fact]
    public void Ranks_compare_ordinally()
    {
        new TaskRank("a").CompareTo(new TaskRank("Z")).Should().BePositive();
        new TaskRank("1").CompareTo(new TaskRank("A")).Should().BeNegative();
    }
}
