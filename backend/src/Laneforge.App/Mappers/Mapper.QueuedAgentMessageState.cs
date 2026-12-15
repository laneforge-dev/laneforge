using Laneforge.App.Live.Models;
using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.App.Mappers;

internal static partial class Mapper
{
    public static QueuedAgentMessageStateContract Map(LiveMessageState state) => state switch
    {
        LiveMessageState.Queued => QueuedAgentMessageStateContract.Queued,
        LiveMessageState.Delivered => QueuedAgentMessageStateContract.Delivered,
        _ => QueuedAgentMessageStateContract.Dropped
    };
}
