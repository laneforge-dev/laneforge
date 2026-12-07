using Laneforge.Contracts.Features.UsageLimits.Models;

namespace Laneforge.Host.Features.UsageLimits.Events;

internal sealed record UsageLimitsUpdated(UsageLimitsSnapshotContract Snapshot) : IEvent;
