using Laneforge.Agents.Models.PendingInputs;
using Laneforge.App.Abstraction.Events;

namespace Laneforge.App.Sessions.PendingInputs;

internal sealed record PendingInputResolved(Guid Id, PendingInputAnswer? Answer) : IEvent;
