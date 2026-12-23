using Laneforge.Contracts.Tasks.Models;

namespace Laneforge.App.Tasks.Lanes;

internal sealed record TaskLaneLinkResult(TaskContract Task, bool Created, int Position);
