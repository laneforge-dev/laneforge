using Laneforge.Contracts.Features.PendingInputs.Models;

namespace Laneforge.Host.Features.PendingInputs.Events;

internal sealed record PendingInputChanged(PendingInputContract Input) : IEvent;
