namespace Laneforge.Core.Store.Models;

internal sealed class LiveMessage
{
    public Guid Id { get; set; }

    public Guid SessionId { get; set; }

    public string Text { get; set; } = "";

    public string AttachmentIds { get; set; } = "";

    public LiveMessageState State { get; set; }

    public DateTimeOffset CreatedAt { get; set => field = value.ToUniversalTime(); }

    public DateTimeOffset UpdatedAt { get; set => field = value.ToUniversalTime(); }
}
