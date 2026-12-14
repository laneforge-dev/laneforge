using Laneforge.Contracts.Sessions.Models;
using Mediator;

namespace Laneforge.App.Sessions.PendingInputs.List;

public sealed record GetPendingInputsQuery(PendingInputStateContract State, Guid? LaneId, int Limit) : IQuery<IReadOnlyList<PendingInputContract>>;
