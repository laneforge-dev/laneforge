using Laneforge.Agents.Models.PendingInputs;
using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.App.Sessions.PendingInputs;

internal sealed record PendingInputEntry(
    Guid Id,
    Guid SessionId,
    Guid LaneId,
    PendingInputSourceContract Source,
    PendingInputRequest Request,
    string InputFingerprint,
    DateTimeOffset CreatedAt);
