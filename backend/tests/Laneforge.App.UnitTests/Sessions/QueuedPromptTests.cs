using Laneforge.Agents.Models.Sessions;
using Laneforge.App.Live.Messages;

namespace Laneforge.App.UnitTests.Sessions;

public sealed class QueuedPromptTests
{
    [Fact]
    public void Messages_are_joined_in_order()
    {
        var prompt = QueuedPrompt.Compose(
        [
            new QueuedMessage(Guid.NewGuid(), "first", [], DateTimeOffset.UnixEpoch),
            new QueuedMessage(Guid.NewGuid(), "second", [], DateTimeOffset.UnixEpoch)
        ]);

        prompt.Should().Contain("first").And.Contain("second");
        prompt.IndexOf("first", StringComparison.Ordinal).Should().BeLessThan(prompt.IndexOf("second", StringComparison.Ordinal));
    }

    [Fact]
    public void Attachment_paths_are_part_of_the_prompt()
    {
        var attachment = new AgentAttachment(Guid.NewGuid(), "shot.png", "/data/shot.png", "image/png", 3);

        var prompt = QueuedPrompt.Compose([new QueuedMessage(Guid.NewGuid(), "look", [attachment], DateTimeOffset.UnixEpoch)]);

        prompt.Should().Contain("/data/shot.png");
    }
}
