namespace Laneforge.App.Live.Models;

[EnumText]
internal enum LiveMessageState
{
    [Text("queued")] Queued,
    [Text("delivered")] Delivered,
    [Text("dropped")] Dropped
}
