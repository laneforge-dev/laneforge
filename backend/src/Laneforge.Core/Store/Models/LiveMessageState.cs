using Laneforge.Generators;

namespace Laneforge.Core.Store.Models;

[EnumText]
internal enum LiveMessageState
{
    [Text("queued")]
    Queued,
    [Text("delivered")]
    Delivered,
    [Text("dropped")]
    Dropped
}
